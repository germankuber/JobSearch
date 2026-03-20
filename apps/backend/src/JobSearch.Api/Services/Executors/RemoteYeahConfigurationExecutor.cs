using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Executors.ExternalJobSites;
using JobSearch.Api.Services.JobProcessing;
using JobSearch.Data;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Executors;

public static class RemoteYeahSelectors
{
    public const string JobCard = "article.job-card";
    public const string JobCardTitle = "a.job-card__title";
    public const string JobCardCompany = ".job-card__company";
    public const string ApplyButton = "button.btn.btn--accent.btn--large";
}

public class RemoteYeahConfigurationExecutor(
    IBrowserAutomation browser,
    ApplicationDbContext dbContext,
    IJobFilteringService jobFilteringService,
    IJobProcessingTracker tracker,
    IExternalJobApplicationHandlerFactory externalHandlerFactory,
    IPendingJobsProcessor pendingJobsProcessor,
    IStructuredLogger<RemoteYeahConfigurationExecutor> logger) : IConfigurationExecutor
{
    private const string RemoteYeahBaseUrl = "https://remoteyeah.com/";
    private const int MaxPages = 10;

    public async Task<ExecutionResult> ExecuteAsync(Process process, CancellationToken cancellationToken)
    {
        var configuration = process.Configuration;

        try
        {
            var remoteYeahConfig = configuration.RemoteYeahConfiguration;
            if (remoteYeahConfig == null)
            {
                return new ExecutionResult(false, Error: "RemoteYeah configuration not found");
            }

            // Initialize tracker
            tracker.Initialize(process.Id);

            logger.LogInformationEvent("remoteyeah", "starting_execution",
                ("ConfigurationName", configuration.Name));

            await tracker.PublishProcessStartedAsync(configuration.Name, cancellationToken);

            await using var page = await browser.NewPageAsync(cancellationToken);

            logger.LogInformationEvent("remoteyeah", "browser_page_created");

            // Process pending jobs that have all answers filled
            try
            {
                var pendingResult = await pendingJobsProcessor.ProcessPendingJobsAsync(
                    page,
                    configuration.Id,
                    process.Id,
                    cancellationToken);

                logger.LogInformationEvent("remoteyeah", "pending_jobs_processed",
                    ("ProcessedCount", pendingResult.ProcessedCount),
                    ("AppliedCount", pendingResult.AppliedCount),
                    ("StillNeedsAnswersCount", pendingResult.StillNeedsAnswersCount));
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, "remoteyeah", "pending_jobs_processing_error");
                // Continue with new jobs even if pending jobs processing fails
            }

            // Build base search URL
            var baseSearchUrl = BuildSearchUrl(remoteYeahConfig);
            var totalJobsProcessed = 0;
            var currentPage = 1;
            var hasMorePages = true;

            // Process pages
            while (hasMorePages && currentPage <= MaxPages)
            {
                var currentSearchUrl = currentPage == 1
                    ? baseSearchUrl
                    : $"{baseSearchUrl}/page/{currentPage}#jobs";

                logger.LogInformationEvent("remoteyeah", "navigating_to_page",
                    ("Page", currentPage),
                    ("Url", currentSearchUrl));

                await page.NavigateAsync(currentSearchUrl, cancellationToken);
                await page.WaitAsync(3000, cancellationToken);

                // Get all job URLs from href attributes
                var jobHrefs = await page.GetAllAttributeValuesAsync(RemoteYeahSelectors.JobCardTitle, "href", cancellationToken);

                logger.LogInformationEvent("remoteyeah", "page_jobs_found",
                    ("Page", currentPage),
                    ("Count", jobHrefs.Count));

                if (jobHrefs.Count == 0)
                {
                    logger.LogInformationEvent("remoteyeah", "no_more_jobs_on_page",
                        ("Page", currentPage));
                    hasMorePages = false;
                    break;
                }

                // Build full URLs
                var jobUrls = jobHrefs
                    .Select(href => string.IsNullOrEmpty(href)
                        ? null
                        : href.StartsWith("http")
                            ? href
                            : $"{RemoteYeahBaseUrl.TrimEnd('/')}{href}")
                    .Where(url => url != null)
                    .Cast<string>()
                    .ToList();

                // Filter already applied jobs using shared service
                var filterResult = await jobFilteringService.FilterAlreadyAppliedAsync(jobUrls, cancellationToken);

                logger.LogInformationEvent("remoteyeah", "page_jobs_filtered",
                    ("Page", currentPage),
                    ("TotalJobs", jobUrls.Count),
                    ("AlreadyApplied", filterResult.AlreadyAppliedCount),
                    ("ToProcess", filterResult.UnprocessedJobs.Count));

                // Process each unapplied job on this page
                foreach (var job in filterResult.UnprocessedJobs)
                {
                    try
                    {
                        await ProcessSingleJobAsync(page, job, currentSearchUrl, configuration, process, cancellationToken);
                        totalJobsProcessed++;
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarningEvent("remoteyeah", "job_processing_error",
                            ("Page", currentPage),
                            ("Index", job.Index),
                            ("Url", job.Url),
                            ("Error", ex.Message));

                        await tracker.RecordResultAsync(new JobResult(JobResultType.Error, Error: ex.Message), cancellationToken);
                    }
                }

                // Move to next page
                currentPage++;
            }

            // Final summary
            logger.LogInformationEvent("remoteyeah", "processing_completed",
                ("TotalPages", currentPage - 1),
                ("TotalJobsProcessed", totalJobsProcessed),
                ("AppliedCount", tracker.AppliedCount),
                ("SkippedCount", tracker.SkippedCount),
                ("NeedsAnswersCount", tracker.NeedsAnswersCount),
                ("NotSupportedCount", tracker.NotSupportedCount),
                ("ErrorCount", tracker.ErrorCount));

            await tracker.PublishProcessCompletedAsync(cancellationToken: cancellationToken);

            return new ExecutionResult(
                true,
                Message: $"Processed {totalJobsProcessed} jobs across {currentPage - 1} pages: {tracker.AppliedCount} applied, {tracker.NeedsAnswersCount} need answers, {tracker.NotSupportedCount} not supported");
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "remoteyeah", "application_error");
            await tracker.PublishProcessCompletedAsync(error: ex.Message, cancellationToken: cancellationToken);
            return new ExecutionResult(false, Error: ex.Message);
        }
    }

    private async Task ProcessSingleJobAsync(
        BrowserPage page,
        JobCandidate job,
        string searchUrl,
        JobSearch.Data.Models.Configuration configuration,
        Process process,
        CancellationToken cancellationToken)
    {
        // Re-navigate to search page if not on it
        var currentPageUrl = await page.GetUrlAsync(cancellationToken);
        if (!currentPageUrl.Contains(searchUrl.Split('?')[0]))
        {
            logger.LogInformationEvent("remoteyeah", "returning_to_search",
                ("CurrentUrl", currentPageUrl));
            await page.NavigateAsync(searchUrl, cancellationToken);
            await page.WaitAsync(2000, cancellationToken);
        }

        // Get job info
        var jobTitle = await page.GetTextContentNthAsync(RemoteYeahSelectors.JobCardTitle, job.Index, cancellationToken);
        var company = await page.GetTextContentNthAsync(RemoteYeahSelectors.JobCardCompany, job.Index, cancellationToken);

        logger.LogInformationEvent("remoteyeah", "processing_job",
            ("Index", job.Index),
            ("JobTitle", jobTitle ?? "Unknown"),
            ("Company", company ?? "Unknown"),
            ("Url", job.Url));

        // Click on job card
        await page.ClickNthAsync(RemoteYeahSelectors.JobCardTitle, job.Index, cancellationToken);
        await page.WaitAsync(2000, cancellationToken);

        // Check if Apply button exists
        var applyButtonCount = await page.CountAsync(RemoteYeahSelectors.ApplyButton, cancellationToken);

        if (applyButtonCount == 0)
        {
            logger.LogWarningEvent("remoteyeah", "apply_button_not_found",
                ("Url", job.Url));
            await tracker.RecordResultAsync(
                new JobResult(JobResultType.Skipped, Message: "Apply button not found"),
                cancellationToken);
            return;
        }

        // Click Apply button and wait for new page
        var externalPage = await browser.WaitForNewPageAsync(
            async () => await page.ClickAsync(RemoteYeahSelectors.ApplyButton, cancellationToken),
            cancellationToken);

        if (externalPage == null)
        {
            logger.LogWarningEvent("remoteyeah", "no_popup_opened",
                ("Url", job.Url));
            await tracker.RecordResultAsync(
                new JobResult(JobResultType.Skipped, Message: "No popup opened"),
                cancellationToken);
            return;
        }

        await using (externalPage)
        {
            await externalPage.WaitAsync(2000, cancellationToken);

            var externalUrl = await externalPage.GetUrlAsync(cancellationToken);
            logger.LogInformationEvent("remoteyeah", "external_page_opened",
                ("Url", externalUrl));

            var handler = externalHandlerFactory.GetHandler(externalUrl);

            if (handler == null)
            {
                var domain = new Uri(externalUrl).Host;
                logger.LogWarningEvent("remoteyeah", "no_handler_for_domain",
                    ("Url", externalUrl),
                    ("Domain", domain));

                // Save the job with NotSupported status so we can track it
                var unsupportedJob = new AppliedJob
                {
                    Url = externalUrl,
                    UrlHash = AppliedJob.ComputeUrlHash(externalUrl),
                    JobTitle = jobTitle?.Trim(),
                    Company = company?.Trim(),
                    Status = AppliedJobStatus.NotSupported,
                    Error = $"No handler for domain: {domain}",
                    ProcessId = process.Id
                };

                dbContext.AppliedJobs.Add(unsupportedJob);
                await dbContext.SaveChangesAsync(cancellationToken);

                await tracker.RecordResultAsync(
                    new JobResult(JobResultType.NotSupported, unsupportedJob, $"Platform not supported: {domain}"),
                    cancellationToken);
                return;
            }

            logger.LogInformationEvent("remoteyeah", "using_external_handler",
                ("Handler", handler.Domain),
                ("Url", externalUrl));

            var externalContext = new ExternalApplicationContext(
                ConfigurationId: configuration.Id,
                ProcessId: process.Id,
                JobUrl: externalUrl,
                SourceUrl: job.Url,
                JobTitle: jobTitle?.Trim(),
                Company: company?.Trim());

            var externalResult = await handler.ApplyAsync(externalPage, externalContext, cancellationToken);

            logger.LogInformationEvent("remoteyeah", "external_handler_completed",
                ("Handler", handler.Domain),
                ("Applied", externalResult.Applied),
                ("NeedsAnswers", externalResult.NeedsAnswers),
                ("Message", externalResult.Message ?? ""));

            // Record result using tracker
            if (externalResult.Applied)
            {
                await tracker.RecordResultAsync(
                    new JobResult(JobResultType.Applied, externalResult.AppliedJob, $"Applied to {jobTitle} at {company}"),
                    cancellationToken);
            }
            else if (externalResult.NeedsAnswers)
            {
                await tracker.RecordResultAsync(
                    new JobResult(JobResultType.NeedsAnswers, externalResult.AppliedJob, $"{jobTitle} needs answers"),
                    cancellationToken);
            }
            else if (externalResult.AlreadyApplied)
            {
                await tracker.RecordResultAsync(
                    new JobResult(JobResultType.AlreadyApplied, externalResult.AppliedJob),
                    cancellationToken);
            }
        }
        // External page is disposed (closed) here

        // Small delay between jobs
        await page.WaitAsync(1000, cancellationToken);
    }

    private static string BuildSearchUrl(RemoteYeahConfiguration config) =>
        $"{RemoteYeahBaseUrl}{config.SearchParams}";
}

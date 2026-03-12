using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Executors.ExternalJobSites;
using JobSearch.Api.Services.JobProcessing;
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
    IJobFilteringService jobFilteringService,
    IJobProcessingTracker tracker,
    IExternalJobApplicationHandlerFactory externalHandlerFactory,
    IPendingJobsProcessor pendingJobsProcessor,
    IStructuredLogger<RemoteYeahConfigurationExecutor> logger) : IConfigurationExecutor
{
    private const string RemoteYeahBaseUrl = "https://remoteyeah.com/";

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

            // Navigate to RemoteYeah search URL
            var searchUrl = BuildSearchUrl(remoteYeahConfig);
            logger.LogInformationEvent("remoteyeah", "navigating_to_search",
                ("Url", searchUrl));

            await page.NavigateAsync(searchUrl, cancellationToken);
            await page.WaitAsync(3000, cancellationToken);

            // Get all job URLs from href attributes
            var jobHrefs = await page.GetAllAttributeValuesAsync(RemoteYeahSelectors.JobCardTitle, "href", cancellationToken);

            logger.LogInformationEvent("remoteyeah", "jobs_found",
                ("Count", jobHrefs.Count));

            if (jobHrefs.Count == 0)
            {
                await tracker.PublishProcessCompletedAsync("No jobs found for this search", cancellationToken: cancellationToken);
                return new ExecutionResult(true, Message: "No jobs found for this search");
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

            logger.LogInformationEvent("remoteyeah", "jobs_filtered",
                ("TotalJobs", jobUrls.Count),
                ("AlreadyApplied", filterResult.AlreadyAppliedCount),
                ("ToProcess", filterResult.UnprocessedJobs.Count));

            if (filterResult.UnprocessedJobs.Count == 0)
            {
                // Re-initialize with initial skipped count
                tracker.Initialize(process.Id, filterResult.AlreadyAppliedCount);
                await tracker.PublishProcessCompletedAsync($"All {jobUrls.Count} jobs already applied", cancellationToken: cancellationToken);
                return new ExecutionResult(true, Message: $"All {jobUrls.Count} jobs already applied");
            }

            // Re-initialize tracker with initial skipped count
            tracker.Initialize(process.Id, filterResult.AlreadyAppliedCount);

            // Process each unapplied job
            foreach (var job in filterResult.UnprocessedJobs)
            {
                try
                {
                    await ProcessSingleJobAsync(page, job, searchUrl, configuration, process, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogWarningEvent("remoteyeah", "job_processing_error",
                        ("Index", job.Index),
                        ("Url", job.Url),
                        ("Error", ex.Message));

                    await tracker.RecordResultAsync(new JobResult(JobResultType.Error, Error: ex.Message), cancellationToken);
                }
            }

            // Final summary
            logger.LogInformationEvent("remoteyeah", "processing_completed",
                ("AppliedCount", tracker.AppliedCount),
                ("SkippedCount", tracker.SkippedCount),
                ("NeedsAnswersCount", tracker.NeedsAnswersCount),
                ("ErrorCount", tracker.ErrorCount));

            await tracker.PublishProcessCompletedAsync(cancellationToken: cancellationToken);

            return new ExecutionResult(
                true,
                Message: $"Processed {filterResult.UnprocessedJobs.Count} jobs: {tracker.AppliedCount} applied, {tracker.NeedsAnswersCount} need answers");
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
                logger.LogWarningEvent("remoteyeah", "no_handler_for_domain",
                    ("Url", externalUrl));
                await tracker.RecordResultAsync(
                    new JobResult(JobResultType.Skipped, Message: $"No handler for domain: {new Uri(externalUrl).Host}"),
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

using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Events;
using JobSearch.Api.Services.Executors.ExternalJobSites;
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
    IExternalJobApplicationHandlerFactory externalHandlerFactory,
    IJobProcessingEventService eventService,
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

            logger.LogInformationEvent("remoteyeah", "starting_execution",
                ("ConfigurationName", configuration.Name));

            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.ProcessStarted,
                process.Id,
                Message: $"Starting execution for {configuration.Name}"));

            await using var page = await browser.NewPageAsync(cancellationToken);

            logger.LogInformationEvent("remoteyeah", "browser_page_created");

            // Navigate to RemoteYeah search URL
            var searchUrl = BuildSearchUrl(remoteYeahConfig);
            logger.LogInformationEvent("remoteyeah", "navigating_to_search",
                ("Url", searchUrl));

            await page.NavigateAsync(searchUrl, cancellationToken);
            await page.WaitAsync(3000, cancellationToken);

            // Get count of job cards
            var jobCount = await page.CountAsync(RemoteYeahSelectors.JobCard, cancellationToken);

            logger.LogInformationEvent("remoteyeah", "jobs_found",
                ("Count", jobCount));

            if (jobCount == 0)
            {
                await eventService.PublishAsync(new JobProcessingEvent(
                    JobProcessingEventType.ProcessCompleted,
                    process.Id,
                    Message: "No jobs found for this search"));

                return new ExecutionResult(true, Message: "No jobs found for this search");
            }

            // Extract job title and company before clicking
            var jobTitle = await page.GetTextContentNthAsync(RemoteYeahSelectors.JobCardTitle, 0, cancellationToken);
            var company = await page.GetTextContentNthAsync(RemoteYeahSelectors.JobCardCompany, 0, cancellationToken);

            logger.LogInformationEvent("remoteyeah", "clicking_first_job",
                ("JobTitle", jobTitle ?? "Unknown"),
                ("Company", company ?? "Unknown"));

            await page.ClickNthAsync(RemoteYeahSelectors.JobCardTitle, 0, cancellationToken);
            await page.WaitAsync(2000, cancellationToken);

            var jobDetailUrl = await page.GetUrlAsync(cancellationToken);
            logger.LogInformationEvent("remoteyeah", "job_detail_opened",
                ("Url", jobDetailUrl),
                ("JobTitle", jobTitle ?? "Unknown"),
                ("Company", company ?? "Unknown"));

            // Check if Apply button exists
            var applyButtonCount = await page.CountAsync(RemoteYeahSelectors.ApplyButton, cancellationToken);

            if (applyButtonCount == 0)
            {
                logger.LogWarningEvent("remoteyeah", "apply_button_not_found",
                    ("Url", jobDetailUrl));

                await eventService.PublishAsync(new JobProcessingEvent(
                    JobProcessingEventType.ProcessCompleted,
                    process.Id,
                    Message: "Apply button not found on job page"));

                return new ExecutionResult(true, Message: "Apply button not found on job page");
            }

            logger.LogInformationEvent("remoteyeah", "clicking_apply",
                ("Url", jobDetailUrl));

            // Click Apply button and wait for new page (external job site opens in new tab)
            var externalPage = await browser.WaitForNewPageAsync(
                async () => await page.ClickAsync(RemoteYeahSelectors.ApplyButton, cancellationToken),
                cancellationToken);

            if (externalPage == null)
            {
                logger.LogWarningEvent("remoteyeah", "no_popup_opened",
                    ("Url", jobDetailUrl));

                return new ExecutionResult(true, Message: "Apply clicked but no external page opened");
            }

            await using (externalPage)
            {
                await externalPage.WaitAsync(2000, cancellationToken);

                var externalUrl = await externalPage.GetUrlAsync(cancellationToken);
                logger.LogInformationEvent("remoteyeah", "external_page_opened",
                    ("Url", externalUrl));

                // Get the appropriate handler for this external site
                var handler = externalHandlerFactory.GetHandler(externalUrl);

                if (handler == null)
                {
                    logger.LogWarningEvent("remoteyeah", "no_handler_for_domain",
                        ("Url", externalUrl));

                    await eventService.PublishAsync(new JobProcessingEvent(
                        JobProcessingEventType.ProcessCompleted,
                        process.Id,
                        Message: $"No handler for external site: {externalUrl}"));

                    return new ExecutionResult(
                        true,
                        Message: $"Opened external site but no handler available: {externalUrl}");
                }

                logger.LogInformationEvent("remoteyeah", "using_external_handler",
                    ("Handler", handler.Domain),
                    ("Url", externalUrl));

                // Create context for the external handler
                var externalContext = new ExternalApplicationContext(
                    ConfigurationId: configuration.Id,
                    ProcessId: process.Id,
                    JobUrl: externalUrl,
                    JobTitle: jobTitle?.Trim(),
                    Company: company?.Trim());

                // Let the external handler process the application
                var externalResult = await handler.ApplyAsync(externalPage, externalContext, cancellationToken);

                logger.LogInformationEvent("remoteyeah", "external_handler_completed",
                    ("Handler", handler.Domain),
                    ("Success", externalResult.Success),
                    ("Applied", externalResult.Applied),
                    ("NeedsAnswers", externalResult.NeedsAnswers),
                    ("Message", externalResult.Message ?? ""),
                    ("Error", externalResult.Error ?? ""));

                // Determine the event type based on result
                var eventType = externalResult.Applied
                    ? JobProcessingEventType.JobApplied
                    : externalResult.NeedsAnswers
                        ? JobProcessingEventType.JobNeedsAnswers
                        : JobProcessingEventType.ProcessCompleted;

                await eventService.PublishAsync(new JobProcessingEvent(
                    eventType,
                    process.Id,
                    AppliedJob: externalResult.AppliedJob != null
                        ? JobProcessingEvent.FromAppliedJob(externalResult.AppliedJob)
                        : null,
                    AppliedCount: externalResult.Applied ? 1 : 0,
                    NeedsAnswersCount: externalResult.NeedsAnswers ? 1 : 0,
                    Message: externalResult.Message,
                    Error: externalResult.Error));

                return new ExecutionResult(
                    externalResult.Success,
                    Message: externalResult.Message,
                    Error: externalResult.Error);
            }
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "remoteyeah", "application_error");

            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.ProcessCompleted,
                process.Id,
                Error: ex.Message));

            return new ExecutionResult(false, Error: ex.Message);
        }
    }

    private static string BuildSearchUrl(RemoteYeahConfiguration config) =>
        $"{RemoteYeahBaseUrl}{config.SearchParams}";
}

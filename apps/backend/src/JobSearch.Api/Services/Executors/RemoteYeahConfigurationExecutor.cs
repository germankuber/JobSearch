using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Events;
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

            // Get all job card URLs
            var jobUrls = await page.GetAllAttributeValuesAsync(RemoteYeahSelectors.JobCardTitle, "href", cancellationToken);

            logger.LogInformationEvent("remoteyeah", "jobs_found",
                ("Count", jobUrls.Count));

            if (jobUrls.Count == 0)
            {
                await eventService.PublishAsync(new JobProcessingEvent(
                    JobProcessingEventType.ProcessCompleted,
                    process.Id,
                    Message: "No jobs found for this search"));

                return new ExecutionResult(true, Message: "No jobs found for this search");
            }

            var appliedCount = 0;
            var processedCount = 0;

            foreach (var jobUrl in jobUrls)
            {
                processedCount++;

                logger.LogInformationEvent("remoteyeah", "processing_job",
                    ("JobNumber", processedCount),
                    ("TotalJobs", jobUrls.Count),
                    ("Url", jobUrl));

                await eventService.PublishAsync(new JobProcessingEvent(
                    JobProcessingEventType.JobApplied,
                    process.Id,
                    TotalProcessed: processedCount,
                    AppliedCount: appliedCount,
                    Message: $"Processing job {processedCount}/{jobUrls.Count}"));

                // Navigate to job detail page
                await page.NavigateAsync(jobUrl, cancellationToken);
                await page.WaitAsync(2000, cancellationToken);

                // Check if Apply button exists
                var applyButtonCount = await page.CountAsync(RemoteYeahSelectors.ApplyButton, cancellationToken);

                if (applyButtonCount > 0)
                {
                    logger.LogInformationEvent("remoteyeah", "clicking_apply",
                        ("Url", jobUrl));

                    // Click Apply button (this opens external site in new tab)
                    await page.ClickAsync(RemoteYeahSelectors.ApplyButton, cancellationToken);
                    await page.WaitAsync(1500, cancellationToken);

                    appliedCount++;

                    logger.LogInformationEvent("remoteyeah", "apply_clicked",
                        ("Url", jobUrl),
                        ("AppliedCount", appliedCount));
                }
                else
                {
                    logger.LogWarningEvent("remoteyeah", "apply_button_not_found",
                        ("Url", jobUrl));
                }

                // Small delay between jobs
                await page.WaitAsync(1000, cancellationToken);
            }

            logger.LogInformationEvent("remoteyeah", "processing_complete",
                ("ProcessedCount", processedCount),
                ("AppliedCount", appliedCount));

            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.ProcessCompleted,
                process.Id,
                TotalProcessed: processedCount,
                AppliedCount: appliedCount,
                Message: $"Processed {processedCount} jobs, clicked Apply on {appliedCount}"));

            return new ExecutionResult(
                true,
                Message: $"Processed {processedCount} jobs, clicked Apply on {appliedCount}");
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

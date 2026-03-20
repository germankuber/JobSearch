using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Executors.ExternalJobSites;
using JobSearch.Data;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.JobProcessing;

public class PendingJobsProcessor(
    ApplicationDbContext dbContext,
    IJobFilteringService jobFilteringService,
    IJobProcessingTracker tracker,
    IExternalJobApplicationHandlerFactory externalHandlerFactory,
    IStructuredLogger<PendingJobsProcessor> logger) : IPendingJobsProcessor
{
    public async Task<PendingJobsProcessingResult> ProcessPendingJobsAsync(
        BrowserPage page,
        Guid configurationId,
        Guid processId,
        CancellationToken cancellationToken)
    {
        var pendingJobs = await jobFilteringService.GetPendingJobsReadyToRetryAsync(cancellationToken);

        logger.LogInformationEvent("pending_jobs_processor", "found_pending_jobs",
            ("Count", pendingJobs.Count));

        if (pendingJobs.Count == 0)
        {
            return new PendingJobsProcessingResult(0, 0, 0, 0);
        }

        var appliedCount = 0;
        var stillNeedsAnswersCount = 0;
        var errorCount = 0;

        foreach (var pendingJob in pendingJobs)
        {
            try
            {
                logger.LogInformationEvent("pending_jobs_processor", "retrying_job",
                    ("JobTitle", pendingJob.JobTitle ?? "Unknown"),
                    ("Company", pendingJob.Company ?? "Unknown"),
                    ("Url", pendingJob.Url));

                // Get the handler for this job's domain
                var handler = externalHandlerFactory.GetHandler(pendingJob.Url);

                if (handler == null)
                {
                    logger.LogWarningEvent("pending_jobs_processor", "no_handler_for_domain",
                        ("Url", pendingJob.Url));
                    errorCount++;
                    continue;
                }

                // Navigate to the job URL
                await page.NavigateAsync(pendingJob.Url, cancellationToken);
                await page.WaitAsync(2000, cancellationToken);

                // Create context for the handler
                var context = new ExternalApplicationContext(
                    ConfigurationId: configurationId,
                    ProcessId: processId,
                    JobUrl: pendingJob.Url,
                    SourceUrl: pendingJob.Url,
                    JobTitle: pendingJob.JobTitle,
                    Company: pendingJob.Company);

                // Apply using the external handler
                var result = await handler.ApplyAsync(page, context, cancellationToken);

                if (result.Applied)
                {
                    pendingJob.Status = AppliedJobStatus.Applied;
                    await dbContext.SaveChangesAsync(cancellationToken);
                    appliedCount++;

                    await tracker.RecordResultAsync(
                        new JobResult(JobResultType.Applied, result.AppliedJob, "Pending job applied successfully"),
                        cancellationToken);

                    logger.LogInformationEvent("pending_jobs_processor", "job_applied",
                        ("JobTitle", pendingJob.JobTitle ?? "Unknown"));
                }
                else if (result.NeedsAnswers)
                {
                    stillNeedsAnswersCount++;

                    await tracker.RecordResultAsync(
                        new JobResult(JobResultType.NeedsAnswers, result.AppliedJob, "Job still needs answers"),
                        cancellationToken);

                    logger.LogInformationEvent("pending_jobs_processor", "job_still_needs_answers",
                        ("JobTitle", pendingJob.JobTitle ?? "Unknown"));
                }
                else if (result.AlreadyApplied)
                {
                    pendingJob.Status = AppliedJobStatus.AlreadyApplied;
                    await dbContext.SaveChangesAsync(cancellationToken);

                    await tracker.RecordResultAsync(
                        new JobResult(JobResultType.AlreadyApplied, Message: "Already applied to this job"),
                        cancellationToken);

                    logger.LogInformationEvent("pending_jobs_processor", "job_already_applied",
                        ("JobTitle", pendingJob.JobTitle ?? "Unknown"));
                }

                await page.WaitAsync(1000, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, "pending_jobs_processor", "job_processing_error",
                    ("JobTitle", pendingJob.JobTitle ?? "Unknown"),
                    ("Error", ex.Message));
                errorCount++;
            }
        }

        logger.LogInformationEvent("pending_jobs_processor", "processing_completed",
            ("ProcessedCount", pendingJobs.Count),
            ("AppliedCount", appliedCount),
            ("StillNeedsAnswersCount", stillNeedsAnswersCount),
            ("ErrorCount", errorCount));

        return new PendingJobsProcessingResult(
            pendingJobs.Count,
            appliedCount,
            stillNeedsAnswersCount,
            errorCount);
    }
}

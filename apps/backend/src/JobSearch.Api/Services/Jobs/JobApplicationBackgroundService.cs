using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.Executors;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Jobs;

public interface IJobApplicationBackgroundService
{
    Task ExecuteAsync(Guid processId, CancellationToken cancellationToken = default);
}

public class JobApplicationBackgroundService(
    ApplicationDbContext dbContext,
    IConfigurationExecutorFactory executorFactory,
    IStructuredLogger<JobApplicationBackgroundService> logger) : IJobApplicationBackgroundService
{
    public async Task ExecuteAsync(Guid processId, CancellationToken cancellationToken = default)
    {
        logger.LogInformationEvent("job_application", "process_started",
            ("ProcessId", processId));

        var process = await dbContext.Processes
            .Include(p => p.Configuration)
                .ThenInclude(c => c.LinkedinConfiguration)
            .Include(p => p.Configuration)
                .ThenInclude(c => c.LinkedInFeedConfiguration)
            .Include(p => p.Configuration)
                .ThenInclude(c => c.RemoteYeahConfiguration)
            .Include(p => p.Configuration)
                .ThenInclude(c => c.Provider)
            .FirstOrDefaultAsync(p => p.Id == processId, cancellationToken);

        if (process == null)
        {
            logger.LogErrorEvent("job_application", "process_not_found",
                ("ProcessId", processId));
            throw new InvalidOperationException($"Process {processId} not found");
        }

        logger.LogInformationEvent("job_application", "processing_configuration",
            ("ProcessId", processId),
            ("ConfigurationName", process.Configuration.Name),
            ("Provider", process.Configuration.Provider.Name.ToString()));

        try
        {
            var executor = executorFactory.GetExecutor(process.Configuration.Provider.Name);

            if (executor == null)
            {
                logger.LogErrorEvent("job_application", "executor_not_found",
                    ("ProcessId", processId),
                    ("Provider", process.Configuration.Provider.Name.ToString()));
                throw new InvalidOperationException($"No executor found for provider {process.Configuration.Provider.Name}");
            }

            var result = await executor.ExecuteAsync(process, cancellationToken);

            process.Status = result.Success
                ? ProcessStatus.Completed
                : ProcessStatus.Error;
            process.FinishedAt = DateTime.UtcNow;

            if (result.Success)
            {
                logger.LogInformationEvent("job_application", "process_completed",
                    ("ProcessId", processId),
                    ("Message", result.Message ?? ""));
            }
            else
            {
                logger.LogWarningEvent("job_application", "process_completed_with_error",
                    ("ProcessId", processId),
                    ("Error", result.Error ?? ""));
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (OperationCanceledException ex)
        {
            // Cancellation is expected (server shutdown, job canceled, etc.)
            logger.LogWarningEvent("job_application", "process_canceled",
                ("ProcessId", processId),
                ("Message", ex.Message));

            process.Status = ProcessStatus.Error;
            process.FinishedAt = DateTime.UtcNow;

            // Use CancellationToken.None to ensure we save even if canceled
            await dbContext.SaveChangesAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "job_application", "process_failed",
                ("ProcessId", processId));

            process.Status = ProcessStatus.Error;
            process.FinishedAt = DateTime.UtcNow;

            var errorJob = new AppliedJob
            {
                Url = "N/A",
                UrlHash = AppliedJob.ComputeUrlHash("N/A"),
                Status = AppliedJobStatus.Error,
                Error = ex.Message,
                ProcessId = process.Id
            };
            dbContext.AppliedJobs.Add(errorJob);

            // Use CancellationToken.None to ensure we save the error state
            await dbContext.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }
}

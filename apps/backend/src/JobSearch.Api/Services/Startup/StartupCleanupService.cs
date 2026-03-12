using Hangfire;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace JobSearch.Api.Services.Startup;

public class StartupCleanupSettings
{
    public bool Enabled { get; set; }
    public bool MarkRunningProcessesAsCompleted { get; set; }
    public bool DeletePendingHangfireJobs { get; set; }
}

public class StartupCleanupService(
    IServiceProvider serviceProvider,
    IConfiguration configuration) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = configuration.GetSection("StartupCleanup").Get<StartupCleanupSettings>();

        if (settings is null || !settings.Enabled)
        {
            Log.ForContext("event.module", "startup")
               .ForContext("event.name", "cleanup_skipped")
               .Information("Startup cleanup is disabled");
            return;
        }

        Log.ForContext("event.module", "startup")
           .ForContext("event.name", "cleanup_started")
           .Information("Starting cleanup process");

        using var scope = serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        if (settings.MarkRunningProcessesAsCompleted)
        {
            await MarkRunningProcessesAsCompletedAsync(dbContext, cancellationToken);
        }

        if (settings.DeletePendingHangfireJobs)
        {
            DeletePendingHangfireJobs();
        }

        Log.ForContext("event.module", "startup")
           .ForContext("event.name", "cleanup_completed")
           .Information("Startup cleanup completed");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private static async Task MarkRunningProcessesAsCompletedAsync(
        ApplicationDbContext dbContext,
        CancellationToken cancellationToken)
    {
        var runningProcesses = await dbContext.JobApplicationProcesses
            .Where(p => p.Status == JobApplicationProcessStatus.Running)
            .ToListAsync(cancellationToken);

        if (runningProcesses.Count == 0)
        {
            Log.ForContext("event.module", "startup")
               .ForContext("event.name", "no_running_processes")
               .Information("No running processes found to mark as completed");
            return;
        }

        foreach (var process in runningProcesses)
        {
            process.Status = JobApplicationProcessStatus.Completed;
            process.FinishedAt = DateTime.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        Log.ForContext("event.module", "startup")
           .ForContext("event.name", "processes_marked_completed")
           .ForContext("process_count", runningProcesses.Count)
           .Information("Marked {Count} running processes as completed", runningProcesses.Count);
    }

    private static void DeletePendingHangfireJobs()
    {
        try
        {
            var monitoringApi = JobStorage.Current.GetMonitoringApi();
            var deletedEnqueued = 0;
            var deletedScheduled = 0;
            var deletedProcessing = 0;

            // Delete all enqueued jobs from default queue
            var enqueuedJobs = monitoringApi.EnqueuedJobs("default", 0, int.MaxValue);
            foreach (var job in enqueuedJobs)
            {
                BackgroundJob.Delete(job.Key);
                deletedEnqueued++;
            }

            // Delete all scheduled jobs
            var scheduledJobs = monitoringApi.ScheduledJobs(0, int.MaxValue);
            foreach (var job in scheduledJobs)
            {
                BackgroundJob.Delete(job.Key);
                deletedScheduled++;
            }

            // Delete all processing jobs
            var processingJobs = monitoringApi.ProcessingJobs(0, int.MaxValue);
            foreach (var job in processingJobs)
            {
                BackgroundJob.Delete(job.Key);
                deletedProcessing++;
            }

            Log.ForContext("event.module", "startup")
               .ForContext("event.name", "hangfire_jobs_deleted")
               .ForContext("enqueued_count", deletedEnqueued)
               .ForContext("scheduled_count", deletedScheduled)
               .ForContext("processing_count", deletedProcessing)
               .Information(
                   "Deleted Hangfire jobs: {Enqueued} enqueued, {Scheduled} scheduled, {Processing} processing",
                   deletedEnqueued, deletedScheduled, deletedProcessing);
        }
        catch (Exception ex)
        {
            Log.ForContext("event.module", "startup")
               .ForContext("event.name", "hangfire_cleanup_error")
               .Error(ex, "Error deleting Hangfire jobs");
        }
    }
}

using JobSearch.Api.Services.Events;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.JobProcessing;

public class JobProcessingTracker(IJobProcessingEventService eventService) : IJobProcessingTracker
{
    private Guid _processId;

    public int AppliedCount { get; private set; }
    public int SkippedCount { get; private set; }
    public int NeedsAnswersCount { get; private set; }
    public int ErrorCount { get; private set; }
    public int NotSupportedCount { get; private set; }
    public int TotalProcessed => AppliedCount + SkippedCount + NeedsAnswersCount + ErrorCount + NotSupportedCount;

    public void Initialize(Guid processId, int initialSkippedCount = 0)
    {
        _processId = processId;
        AppliedCount = 0;
        SkippedCount = initialSkippedCount;
        NeedsAnswersCount = 0;
        ErrorCount = 0;
        NotSupportedCount = 0;
    }

    public async Task RecordResultAsync(JobResult result, CancellationToken cancellationToken)
    {
        var eventType = result.Type switch
        {
            JobResultType.Applied => JobProcessingEventType.JobApplied,
            JobResultType.NeedsAnswers => JobProcessingEventType.JobNeedsAnswers,
            JobResultType.AlreadyApplied => JobProcessingEventType.JobAlreadyApplied,
            JobResultType.Skipped => JobProcessingEventType.JobSkipped,
            JobResultType.Error => JobProcessingEventType.JobError,
            JobResultType.NotSupported => JobProcessingEventType.JobNotSupported,
            _ => JobProcessingEventType.JobError
        };

        // Update counts
        switch (result.Type)
        {
            case JobResultType.Applied:
                AppliedCount++;
                break;
            case JobResultType.NeedsAnswers:
                NeedsAnswersCount++;
                break;
            case JobResultType.AlreadyApplied:
            case JobResultType.Skipped:
                SkippedCount++;
                break;
            case JobResultType.Error:
                ErrorCount++;
                break;
            case JobResultType.NotSupported:
                NotSupportedCount++;
                break;
        }

        // Build and publish event
        var evt = new JobProcessingEvent(
            eventType,
            _processId,
            AppliedJob: result.AppliedJob != null
                ? JobProcessingEvent.FromAppliedJob(result.AppliedJob)
                : null,
            TotalProcessed: TotalProcessed,
            AppliedCount: AppliedCount,
            NeedsAnswersCount: NeedsAnswersCount,
            SkippedCount: SkippedCount,
            NotSupportedCount: NotSupportedCount,
            Message: result.Message,
            Error: result.Error);

        await eventService.PublishAsync(evt);
    }

    public async Task PublishProcessStartedAsync(string configurationName, CancellationToken cancellationToken)
    {
        await eventService.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.ProcessStarted,
            _processId,
            Message: $"Starting execution for {configurationName}"));
    }

    public async Task PublishProcessCompletedAsync(string? message = null, string? error = null, CancellationToken cancellationToken = default)
    {
        await eventService.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.ProcessCompleted,
            _processId,
            AppliedCount: AppliedCount,
            SkippedCount: SkippedCount,
            NeedsAnswersCount: NeedsAnswersCount,
            NotSupportedCount: NotSupportedCount,
            Message: message ?? GetSummaryMessage(),
            Error: error));
    }

    public string GetSummaryMessage() =>
        $"Completed: {AppliedCount} applied, {NeedsAnswersCount} need answers, {SkippedCount} skipped, {NotSupportedCount} not supported";
}

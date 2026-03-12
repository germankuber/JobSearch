using JobSearch.Api.Services.Events;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.JobProcessing;

public enum JobResultType
{
    Applied,
    NeedsAnswers,
    AlreadyApplied,
    Skipped,
    Error,
    NotSupported
}

public record JobResult(
    JobResultType Type,
    AppliedJob? AppliedJob = null,
    string? Message = null,
    string? Error = null);

public interface IJobProcessingTracker
{
    int AppliedCount { get; }
    int SkippedCount { get; }
    int NeedsAnswersCount { get; }
    int ErrorCount { get; }
    int NotSupportedCount { get; }
    int TotalProcessed { get; }

    /// <summary>
    /// Initializes the tracker with a process ID and optional initial skipped count.
    /// </summary>
    void Initialize(Guid processId, int initialSkippedCount = 0);

    /// <summary>
    /// Records a job result and publishes the appropriate SSE event.
    /// </summary>
    Task RecordResultAsync(JobResult result, CancellationToken cancellationToken);

    /// <summary>
    /// Publishes the process started event.
    /// </summary>
    Task PublishProcessStartedAsync(string configurationName, CancellationToken cancellationToken);

    /// <summary>
    /// Publishes the process completed event with final summary.
    /// </summary>
    Task PublishProcessCompletedAsync(string? message = null, string? error = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Creates a summary message with current counts.
    /// </summary>
    string GetSummaryMessage();
}

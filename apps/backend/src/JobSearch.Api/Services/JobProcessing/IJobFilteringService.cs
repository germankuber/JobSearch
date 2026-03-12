using JobSearch.Data.Models;

namespace JobSearch.Api.Services.JobProcessing;

public record JobCandidate(
    string Url,
    string UrlHash,
    int Index,
    string? Title = null,
    string? Company = null);

public record FilteredJobsResult(
    List<JobCandidate> UnprocessedJobs,
    int AlreadyAppliedCount);

public interface IJobFilteringService
{
    /// <summary>
    /// Filters a list of job URLs to exclude those already applied to.
    /// </summary>
    Task<FilteredJobsResult> FilterAlreadyAppliedAsync(
        IEnumerable<string> jobUrls,
        CancellationToken cancellationToken);

    /// <summary>
    /// Checks if a single job URL has already been applied to.
    /// </summary>
    Task<(bool IsApplied, AppliedJob? ExistingJob)> CheckIfAppliedAsync(
        string jobUrl,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gets jobs that have NeedsAnswers status but all their questions are now Answered or Skipped.
    /// These jobs are ready to be retried.
    /// </summary>
    Task<List<AppliedJob>> GetPendingJobsReadyToRetryAsync(CancellationToken cancellationToken);
}

using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.JobProcessing;

public record PendingJobsProcessingResult(
    int ProcessedCount,
    int AppliedCount,
    int StillNeedsAnswersCount,
    int ErrorCount);

public interface IPendingJobsProcessor
{
    /// <summary>
    /// Processes pending jobs that have NeedsAnswers status but now have all answers filled.
    /// Uses external handlers for each job based on the job URL domain.
    /// </summary>
    Task<PendingJobsProcessingResult> ProcessPendingJobsAsync(
        BrowserPage page,
        Guid configurationId,
        Guid processId,
        CancellationToken cancellationToken);
}

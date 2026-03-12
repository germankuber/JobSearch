using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.JobProcessing;

public class JobFilteringService(ApplicationDbContext dbContext) : IJobFilteringService
{
    public async Task<FilteredJobsResult> FilterAlreadyAppliedAsync(
        IEnumerable<string> jobUrls,
        CancellationToken cancellationToken)
    {
        var urlList = jobUrls.ToList();
        var urlHashes = urlList.Select(AppliedJob.ComputeUrlHash).ToList();

        // Get already applied or unsupported jobs from DB
        var appliedHashes = await dbContext.AppliedJobs
            .Where(aj => urlHashes.Contains(aj.UrlHash))
            .Where(aj => aj.Status == AppliedJobStatus.Applied ||
                         aj.Status == AppliedJobStatus.AlreadyApplied ||
                         aj.Status == AppliedJobStatus.NotSupported)
            .Select(aj => aj.UrlHash)
            .ToHashSetAsync(cancellationToken);

        // Build list of unprocessed jobs with their indices
        var unprocessedJobs = urlList
            .Select((url, index) => new JobCandidate(
                Url: url,
                UrlHash: urlHashes[index],
                Index: index))
            .Where(j => !appliedHashes.Contains(j.UrlHash))
            .ToList();

        return new FilteredJobsResult(unprocessedJobs, appliedHashes.Count);
    }

    public async Task<(bool IsApplied, AppliedJob? ExistingJob)> CheckIfAppliedAsync(
        string jobUrl,
        CancellationToken cancellationToken)
    {
        var urlHash = AppliedJob.ComputeUrlHash(jobUrl);
        var existingJob = await dbContext.AppliedJobs
            .FirstOrDefaultAsync(aj => aj.UrlHash == urlHash, cancellationToken);

        var isApplied = existingJob?.Status == AppliedJobStatus.Applied ||
                        existingJob?.Status == AppliedJobStatus.AlreadyApplied;

        return (isApplied, existingJob);
    }

    public async Task<List<AppliedJob>> GetPendingJobsReadyToRetryAsync(CancellationToken cancellationToken) =>
        await dbContext.AppliedJobs
            .Include(aj => aj.AppliedJobQuestions)
                .ThenInclude(ajq => ajq.FormQuestion)
            .Where(aj => aj.Status == AppliedJobStatus.NeedsAnswers)
            .Where(aj => aj.AppliedJobQuestions.Count > 0)
            .Where(aj => aj.AppliedJobQuestions.All(q =>
                q.FormQuestion.Status == FormQuestionStatus.Answered ||
                q.FormQuestion.Status == FormQuestionStatus.Skipped))
            .ToListAsync(cancellationToken);
}

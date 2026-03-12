using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Events;

public enum JobProcessingEventType
{
    ProcessStarted,
    JobProcessing,
    JobApplied,
    JobNeedsAnswers,
    JobAlreadyApplied,
    JobSkipped,
    JobError,
    JobNotSupported,
    PageChanged,
    ProcessCompleted
}

public record AppliedJobEvent(
    Guid Id,
    string Url,
    string? JobTitle,
    string? Company,
    string Status,
    DateTime AppliedAt);

public record JobProcessingEvent(
    JobProcessingEventType Type,
    Guid ProcessId,
    AppliedJobEvent? AppliedJob = null,
    int? CurrentPage = null,
    int? TotalProcessed = null,
    int? AppliedCount = null,
    int? NeedsAnswersCount = null,
    int? SkippedCount = null,
    int? NotSupportedCount = null,
    string? Message = null,
    string? Error = null)
{
    public static AppliedJobEvent FromAppliedJob(AppliedJob job) =>
        new(job.Id, job.Url, job.JobTitle, job.Company, job.Status.ToString(), job.AppliedAt);
}

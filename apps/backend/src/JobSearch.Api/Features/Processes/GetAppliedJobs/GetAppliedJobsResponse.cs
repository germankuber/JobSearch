using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetAppliedJobs;

public record GetAppliedJobsResponse(
    Guid ProcessId,
    DateTime StartedAt,
    DateTime? FinishedAt,
    JobApplicationProcessStatus ProcessStatus,
    List<AppliedJobDto> AppliedJobs,
    PaginationInfo Pagination);

public record PaginationInfo(
    int PageNumber,
    int PageSize,
    int TotalCount,
    int TotalPages);

public record AppliedJobDto(
    Guid Id,
    string Url,
    string? JobTitle,
    string? Company,
    AppliedJobStatus Status,
    DateTime AppliedAt,
    int TotalQuestionsCount,
    int PendingQuestionsCount,
    int AnsweredQuestionsCount);

public record AppliedJobQuestionDto(
    Guid Id,
    string QuestionText,
    FormFieldType FieldType,
    string? Answer,
    FormQuestionStatus Status);

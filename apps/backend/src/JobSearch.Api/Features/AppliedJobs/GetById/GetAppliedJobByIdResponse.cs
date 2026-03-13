using JobSearch.Data.Models;

namespace JobSearch.Api.Features.AppliedJobs.GetById;

public record GetAppliedJobByIdResponse(
    Guid Id,
    string Url,
    string? JobTitle,
    string? Company,
    AppliedJobStatus Status,
    string? Error,
    string? JobDescription,
    DateTime AppliedAt,
    Guid ProcessId,
    Guid ConfigurationId,
    string ConfigurationName,
    List<AppliedJobQuestionDto> Questions);

public record AppliedJobQuestionDto(
    Guid Id,
    string QuestionText,
    FormFieldType FieldType,
    List<string>? Options,
    string? Answer,
    FormQuestionStatus Status);

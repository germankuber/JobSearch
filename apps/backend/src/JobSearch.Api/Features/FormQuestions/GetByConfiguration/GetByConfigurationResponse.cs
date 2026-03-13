using JobSearch.Data.Models;

namespace JobSearch.Api.Features.FormQuestions.GetByConfiguration;

public record GetByConfigurationResponse(
    Guid ConfigurationId,
    string ConfigurationName,
    List<ConfigurationFormQuestionDto> Questions,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);

public record ConfigurationFormQuestionDto(
    Guid Id,
    string QuestionText,
    FormFieldType FieldType,
    List<string>? Options,
    string? Answer,
    FormQuestionStatus Status,
    FormQuestionScope Scope,
    DateTime FirstSeenAt,
    string? ValidationError,
    List<AppliedJobSummaryDto> AppliedJobs);

public record AppliedJobSummaryDto(
    Guid Id,
    string? JobTitle,
    string? Company,
    AppliedJobStatus Status);

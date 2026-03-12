using JobSearch.Data.Models;

namespace JobSearch.Api.Features.FormQuestions.GetByConfiguration;

public record GetByConfigurationResponse(
    Guid ConfigurationId,
    string ConfigurationName,
    List<ConfigurationFormQuestionDto> Questions);

public record ConfigurationFormQuestionDto(
    Guid Id,
    string QuestionText,
    FormFieldType FieldType,
    List<string>? Options,
    string? Answer,
    FormQuestionStatus Status,
    FormQuestionScope Scope,
    DateTime FirstSeenAt,
    string? ValidationError);

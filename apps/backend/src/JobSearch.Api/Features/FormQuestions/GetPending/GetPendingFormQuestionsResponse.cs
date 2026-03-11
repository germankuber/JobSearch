using JobSearch.Data.Models;

namespace JobSearch.Api.Features.FormQuestions.GetPending;

public record GetPendingFormQuestionsResponse(
    List<FormQuestionDto> Questions);

public record FormQuestionDto(
    Guid Id,
    string QuestionText,
    FormFieldType FieldType,
    List<string>? Options,
    FormQuestionScope Scope,
    Guid? ProviderId,
    Guid? ConfigurationId,
    DateTime FirstSeenAt);

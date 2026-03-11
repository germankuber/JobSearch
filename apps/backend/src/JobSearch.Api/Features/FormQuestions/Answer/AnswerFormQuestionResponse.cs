using JobSearch.Data.Models;

namespace JobSearch.Api.Features.FormQuestions.Answer;

public record AnswerFormQuestionResponse(
    Guid Id,
    string QuestionText,
    string Answer,
    FormQuestionStatus Status,
    FormQuestionScope Scope,
    Guid? ProviderId,
    Guid? ConfigurationId);

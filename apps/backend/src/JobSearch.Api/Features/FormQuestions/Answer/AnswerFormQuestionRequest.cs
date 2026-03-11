using JobSearch.Data.Models;

namespace JobSearch.Api.Features.FormQuestions.Answer;

public record AnswerFormQuestionRequest(
    string Answer,
    FormQuestionScope Scope,
    Guid? ProviderId,
    Guid? ConfigurationId);

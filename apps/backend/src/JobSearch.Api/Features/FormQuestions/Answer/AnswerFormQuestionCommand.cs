using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.FormQuestions.Answer;

public record AnswerFormQuestionCommand(
    Guid Id,
    string Answer,
    FormQuestionScope Scope,
    Guid? ProviderId,
    Guid? ConfigurationId) : IRequest<IResult>;

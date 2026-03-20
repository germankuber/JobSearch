using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.FormQuestions.BulkAnswer;

public record BulkAnswerQuestionsCommand(
    List<Guid> QuestionIds,
    string Answer,
    FormQuestionScope Scope,
    Guid? ProviderId,
    Guid? ConfigurationId) : IRequest<IResult>;

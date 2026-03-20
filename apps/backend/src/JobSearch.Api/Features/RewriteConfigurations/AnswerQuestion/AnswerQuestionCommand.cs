using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.AnswerQuestion;

public record AnswerQuestionCommand(
    Guid ConfigurationId,
    Guid QuestionId,
    string TargetLanguage) : IRequest<IResult>;

using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RewriteConfigurations.AnswerQuestion;

public record AnswerQuestionCommand(
    Guid ConfigurationId,
    string Question,
    string TargetLanguage) : IRequest<IResult>;

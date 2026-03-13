using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.RewriteConfigurations.AnswerQuestion;

public record AnswerQuestionCommand(
    Guid ConfigurationId,
    Guid QuestionId,
    string TargetLanguage) : IRequest<IResult>;

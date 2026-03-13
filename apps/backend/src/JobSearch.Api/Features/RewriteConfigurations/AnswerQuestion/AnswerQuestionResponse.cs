namespace JobSearch.Api.Features.RewriteConfigurations.AnswerQuestion;

public record AnswerQuestionResponse(
    string Question,
    string Answer,
    Guid ConfigurationId,
    string ConfigurationName);

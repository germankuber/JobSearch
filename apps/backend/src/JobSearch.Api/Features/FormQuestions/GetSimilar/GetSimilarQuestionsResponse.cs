namespace JobSearch.Api.Features.FormQuestions.GetSimilar;

public record GetSimilarQuestionsResponse(
    Guid SourceQuestionId,
    string SourceQuestionText,
    string? SourceAnswer,
    int Threshold,
    List<SimilarQuestionDto> SimilarQuestions);

public record SimilarQuestionDto(
    Guid Id,
    string QuestionText,
    string? CurrentAnswer,
    string Status,
    int SimilarityScore,
    bool IsRecommended);

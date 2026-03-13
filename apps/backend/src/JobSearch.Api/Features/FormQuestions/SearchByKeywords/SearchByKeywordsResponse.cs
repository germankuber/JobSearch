namespace JobSearch.Api.Features.FormQuestions.SearchByKeywords;

public record SearchByKeywordsResponse(
    string SearchKeywords,
    int Threshold,
    List<SimilarQuestionByKeywordsDto> SimilarQuestions);

public record SimilarQuestionByKeywordsDto(
    Guid Id,
    string QuestionText,
    string? CurrentAnswer,
    string Status,
    int SimilarityScore,
    bool IsRecommended);

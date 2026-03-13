namespace JobSearch.Api.Features.FuzzyMatching.Test;

public record TestFuzzyMatchingResponse(
    string InputText,
    int Threshold,
    List<FuzzyMatchResult> Matches);

public record FuzzyMatchResult(
    Guid QuestionId,
    string QuestionText,
    string? Answer,
    string Status,
    int Score,
    int TokenSetScore,
    int TokenSortScore,
    int PartialScore);

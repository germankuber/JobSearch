namespace JobSearch.Api.Features.FuzzyMatching.ExtractKeywords;

public record ExtractKeywordsResponse(
    string OriginalText,
    string Keywords,
    string Language);

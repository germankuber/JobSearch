using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.FuzzyMatching.ExtractKeywords;

public record ExtractKeywordsQuery(
    string Text,
    string Language = "en") : IRequest<IResult>;

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FuzzyMatching.ExtractKeywords;

public record ExtractKeywordsQuery(
    string Text,
    string Language = "en") : IRequest<IResult>;

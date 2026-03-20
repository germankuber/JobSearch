using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FuzzyMatching.ExtractKeywords;

public static class Endpoint
{
    public static void MapExtractKeywordsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/fuzzy-matching/extract-keywords", async (
            ExtractKeywordsQuery query,
            IDispatcher dispatcher) =>
            await dispatcher.Send(query))
            .WithName(nameof(FuzzyMatchingEndpointNames.ExtractKeywords))
            .WithTags(nameof(FuzzyMatchingTags.FuzzyMatching))
            .Produces<ExtractKeywordsResponse>(StatusCodes.Status200OK);
}

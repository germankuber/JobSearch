using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FuzzyMatching.Test;

public static class Endpoint
{
    public static void MapTestFuzzyMatchingEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/fuzzy-matching/test", async (
            string inputText,
            int? threshold,
            IDispatcher dispatcher) =>
            await dispatcher.Send(new TestFuzzyMatchingQuery(inputText, threshold ?? 70)))
            .WithName(nameof(FuzzyMatchingEndpointNames.TestFuzzyMatching))
            .WithTags(nameof(FuzzyMatchingTags.FuzzyMatching))
            .Produces<TestFuzzyMatchingResponse>(StatusCodes.Status200OK);
}

using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.TestFiltering;

public static class Endpoint
{
    public static void MapTestAiFilteringEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/configurations/twitter-feed/test-filtering", async (TestTwitterAiFilteringCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(TwitterFeedConfigurationsEndpointNames.TestTwitterAiFiltering))
            .WithTags(nameof(TwitterFeedConfigurationsTags.TwitterFeedConfigurations))
            .Produces<TestTwitterAiFilteringResponse>(StatusCodes.Status200OK);
}

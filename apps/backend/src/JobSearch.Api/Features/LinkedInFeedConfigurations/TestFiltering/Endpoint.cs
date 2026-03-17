using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.TestFiltering;

public static class Endpoint
{
    public static void MapTestAiFilteringEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/linkedin-feed-configurations/test-filtering",
            async (TestAiFilteringCommand command, IDispatcher dispatcher) =>
                await dispatcher.Send(command))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.TestAiFiltering))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<TestAiFilteringResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);
}

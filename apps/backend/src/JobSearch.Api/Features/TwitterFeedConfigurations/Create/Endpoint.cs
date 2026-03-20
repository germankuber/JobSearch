using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.Create;

public static class Endpoint
{
    public static void MapCreateTwitterFeedConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/configurations/twitter-feed", async (CreateTwitterFeedConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(TwitterFeedConfigurationsEndpointNames.CreateTwitterFeedConfiguration))
            .WithTags(nameof(TwitterFeedConfigurationsTags.TwitterFeedConfigurations))
            .Produces<CreateTwitterFeedConfigurationResponse>(StatusCodes.Status201Created);
}

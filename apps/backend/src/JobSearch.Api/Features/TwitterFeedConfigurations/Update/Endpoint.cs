using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.Update;

public static class Endpoint
{
    public static void MapUpdateTwitterFeedConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/configurations/twitter-feed/{id:guid}", async (Guid id, UpdateTwitterFeedConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command with { Id = id }))
            .WithName(nameof(TwitterFeedConfigurationsEndpointNames.UpdateTwitterFeedConfiguration))
            .WithTags(nameof(TwitterFeedConfigurationsTags.TwitterFeedConfigurations))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
}

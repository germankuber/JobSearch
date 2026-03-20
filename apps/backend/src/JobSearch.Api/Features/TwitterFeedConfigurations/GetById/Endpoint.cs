using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetById;

public static class Endpoint
{
    public static void MapGetTwitterFeedConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/twitter-feed/{id:guid}", async (Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new GetTwitterFeedConfigurationQuery(id)))
            .WithName(nameof(TwitterFeedConfigurationsEndpointNames.GetTwitterFeedConfiguration))
            .WithTags(nameof(TwitterFeedConfigurationsTags.TwitterFeedConfigurations))
            .Produces<GetTwitterFeedConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

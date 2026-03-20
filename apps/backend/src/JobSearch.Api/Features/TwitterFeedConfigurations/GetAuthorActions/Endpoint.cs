using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetAuthorActions;

public static class Endpoint
{
    public static void MapGetAuthorActionsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/twitter-feed/{configurationId:guid}/author-actions",
            async (Guid configurationId, int? pageNumber, int? pageSize, IDispatcher dispatcher) =>
                await dispatcher.Send(new GetTwitterAuthorActionsQuery(configurationId, pageNumber ?? 1, pageSize ?? 20)))
            .WithName(nameof(TwitterFeedConfigurationsEndpointNames.GetTwitterAuthorActions))
            .WithTags(nameof(TwitterFeedConfigurationsTags.TwitterFeedConfigurations))
            .Produces<GetTwitterAuthorActionsResponse>(StatusCodes.Status200OK);
}

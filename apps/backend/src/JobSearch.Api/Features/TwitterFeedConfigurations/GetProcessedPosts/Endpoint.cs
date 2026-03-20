using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetProcessedPosts;

public static class Endpoint
{
    public static void MapGetProcessedPostsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/twitter-feed/{configurationId:guid}/processed-posts",
            async (Guid configurationId, int? pageNumber, int? pageSize,
                   TwitterProcessedPostStatus? status, Guid? processId, string? contentFilter,
                   IDispatcher dispatcher) =>
                await dispatcher.Send(new GetTwitterProcessedPostsQuery(
                    configurationId, pageNumber ?? 1, pageSize ?? 20, status, processId, contentFilter)))
            .WithName(nameof(TwitterFeedConfigurationsEndpointNames.GetTwitterProcessedPosts))
            .WithTags(nameof(TwitterFeedConfigurationsTags.TwitterFeedConfigurations))
            .Produces<GetTwitterProcessedPostsResponse>(StatusCodes.Status200OK);
}

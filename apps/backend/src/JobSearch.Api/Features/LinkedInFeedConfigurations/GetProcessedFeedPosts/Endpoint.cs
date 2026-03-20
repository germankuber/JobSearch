using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetProcessedFeedPosts;

public static class Endpoint
{
    public static void MapGetProcessedFeedPostsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/linkedin-feed-configurations/{configurationId}/processed-feed-posts", async (
            Guid configurationId,
            int? pageNumber,
            int? pageSize,
            LinkedInProcessedFeedPostStatus? status,
            Guid? processId,
            string? contentFilter,
            IDispatcher dispatcher) =>
                await dispatcher.Send(new GetProcessedFeedPostsQuery(
                    configurationId,
                    pageNumber ?? 1,
                    pageSize ?? 20,
                    status,
                    processId,
                    contentFilter)))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.GetProcessedFeedPosts))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<GetProcessedFeedPostsResponse>(StatusCodes.Status200OK);
}

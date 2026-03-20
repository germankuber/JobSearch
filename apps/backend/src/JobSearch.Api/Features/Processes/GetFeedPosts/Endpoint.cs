using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetFeedPosts;

public static class Endpoint
{
    public static void MapGetFeedPostsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/processes/{processId}/feed-posts", async (
            Guid processId,
            int? pageNumber,
            int? pageSize,
            LinkedInProcessedFeedPostStatus? status,
            string? contentFilter,
            IDispatcher dispatcher) =>
                await dispatcher.Send(new GetFeedPostsQuery(
                    processId,
                    pageNumber ?? 1,
                    pageSize ?? 10,
                    status,
                    contentFilter)))
            .WithName(nameof(ProcessesEndpointNames.GetFeedPosts))
            .WithTags(nameof(ProcessesTags.Processes))
            .Produces<GetFeedPostsResponse>(StatusCodes.Status200OK);
}

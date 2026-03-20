using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Processes.RejectFeedPost;

public static class Endpoint
{
    public static void MapRejectFeedPostEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/processes/feed-posts/{feedPostId:guid}/reject",
            async (Guid feedPostId, IDispatcher dispatcher) =>
                await dispatcher.Send(new RejectFeedPostCommand(feedPostId)))
            .WithName(nameof(ProcessesEndpointNames.RejectFeedPost))
            .WithTags(nameof(ProcessesTags.Processes))
            .Produces<RejectFeedPostResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status400BadRequest);
}

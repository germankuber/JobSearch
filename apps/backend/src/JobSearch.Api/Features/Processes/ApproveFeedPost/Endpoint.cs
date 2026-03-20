using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Processes.ApproveFeedPost;

public static class Endpoint
{
    public static void MapApproveFeedPostEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/processes/feed-posts/{feedPostId:guid}/approve",
            async (Guid feedPostId, IDispatcher dispatcher) =>
                await dispatcher.Send(new ApproveFeedPostCommand(feedPostId)))
            .WithName(nameof(ProcessesEndpointNames.ApproveFeedPost))
            .WithTags(nameof(ProcessesTags.Processes))
            .Produces<ApproveFeedPostResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status400BadRequest);
}

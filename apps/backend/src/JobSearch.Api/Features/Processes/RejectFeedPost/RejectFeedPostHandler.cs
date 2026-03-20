using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Processes.RejectFeedPost;

public class RejectFeedPostHandler(ApplicationDbContext dbContext)
    : IRequestHandler<RejectFeedPostCommand, IResult>
{
    public async Task<IResult> OnHandle(RejectFeedPostCommand request, CancellationToken cancellationToken)
    {
        var feedPost = await dbContext.LinkedInProcessedFeedPosts
            .FirstOrDefaultAsync(p => p.Id == request.FeedPostId, cancellationToken);

        if (feedPost is null)
            return Results.NotFound(new { Message = "Feed post not found" });

        if (feedPost.Status != LinkedInProcessedFeedPostStatus.PendingApproval)
            return Results.BadRequest(new { Message = "Feed post is not pending approval" });

        feedPost.Status = LinkedInProcessedFeedPostStatus.Rejected;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new RejectFeedPostResponse(feedPost.Id, feedPost.Status));
    }
}

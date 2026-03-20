using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Processes.ApproveFeedPost;

public class ApproveFeedPostHandler(ApplicationDbContext dbContext)
    : IRequestHandler<ApproveFeedPostCommand, IResult>
{
    public async Task<IResult> OnHandle(ApproveFeedPostCommand request, CancellationToken cancellationToken)
    {
        var feedPost = await dbContext.LinkedInProcessedFeedPosts
            .FirstOrDefaultAsync(p => p.Id == request.FeedPostId, cancellationToken);

        if (feedPost is null)
            return Results.NotFound(new { Message = "Feed post not found" });

        if (feedPost.Status != LinkedInProcessedFeedPostStatus.PendingApproval)
            return Results.BadRequest(new { Message = "Feed post is not pending approval" });

        feedPost.Status = LinkedInProcessedFeedPostStatus.Approved;
        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new ApproveFeedPostResponse(feedPost.Id, feedPost.Status));
    }
}

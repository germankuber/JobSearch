using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Feed action for liking posts.
/// </summary>
public class LikeFeedAction(IStructuredLogger<LikeFeedAction> logger) : IFeedAction
{
    private int _currentCount;

    public string Name => "Like";
    public int Priority => 10;

    public bool IsEnabled(LinkedInFeedConfiguration config) =>
        config.LikeEnabled;

    public ActionExecutionMode GetMode(LinkedInFeedConfiguration config) =>
        config.LikeMode;

    public int GetCurrentCount() => _currentCount;

    public int GetMaxCount(LinkedInFeedConfiguration config) =>
        config.MaxLikesPerSession;

    public async Task<bool> IsAlreadyPerformedAsync(FeedActionContext context, CancellationToken cancellationToken)
    {
        var likedCount = await context.Page.CountNthAsync(
            LinkedInFeedSelectors.Feed.Post,
            context.PostIndex,
            LinkedInFeedSelectors.Like.ButtonLiked,
            cancellationToken);

        return likedCount > 0;
    }

    public async Task<FeedActionResult> ExecuteAsync(FeedActionContext context, CancellationToken cancellationToken)
    {
        var mode = GetMode(context.Config);

        if (mode == ActionExecutionMode.RequireApproval)
        {
            logger.LogInformationEvent("feed-action", "like_pending_approval",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: "Post saved for approval (like)",
                RequiresApproval: true);
        }

        try
        {
            var alreadyLiked = await IsAlreadyPerformedAsync(context, cancellationToken);

            if (alreadyLiked)
            {
                logger.LogInformationEvent("feed-action", "post_already_liked",
                    ("PostIndex", context.PostIndex),
                    ("PostUrn", context.PostUrn ?? "unknown"));

                return new FeedActionResult(
                    Success: true,
                    ActionName: Name,
                    Message: "Post already liked");
            }

            logger.LogInformationEvent("feed-action", "attempting_like",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            await context.Page.ClickInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
                LinkedInFeedSelectors.Like.Button,
                cancellationToken);

            _currentCount++;
            await context.Page.WaitAsync(800, cancellationToken);

            logger.LogInformationEvent("feed-action", "liked_post",
                ("PostIndex", context.PostIndex),
                ("TotalLikes", _currentCount),
                ("MaxLikes", GetMaxCount(context.Config)));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: $"Liked post ({_currentCount}/{GetMaxCount(context.Config)})");
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("feed-action", "like_failed",
                ("PostIndex", context.PostIndex),
                ("Error", ex.Message));

            return new FeedActionResult(
                Success: false,
                ActionName: Name,
                Error: ex.Message);
        }
    }
}

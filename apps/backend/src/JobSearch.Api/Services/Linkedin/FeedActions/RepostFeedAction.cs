using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Feed action for instant reposting (without comment).
/// Opens the repost dropdown and clicks the "Repost" option.
/// </summary>
public class RepostFeedAction(IStructuredLogger<RepostFeedAction> logger) : IFeedAction
{
    private int _currentCount;

    public string Name => "Repost";
    public int Priority => 20;

    public bool IsEnabled(LinkedInFeedConfiguration config) =>
        config.ShareEnabled;

    public ActionExecutionMode GetMode(LinkedInFeedConfiguration config) =>
        config.ShareMode;

    public int GetCurrentCount() => _currentCount;

    public int GetMaxCount(LinkedInFeedConfiguration config) =>
        config.MaxSharesPerSession;

    public Task<bool> IsAlreadyPerformedAsync(FeedActionContext context, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    public async Task<FeedActionResult> ExecuteAsync(FeedActionContext context, CancellationToken cancellationToken)
    {
        var mode = GetMode(context.Config);

        if (mode == ActionExecutionMode.RequireApproval)
        {
            logger.LogInformationEvent("feed-action", "repost_pending_approval",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: "Post saved for approval (repost)",
                RequiresApproval: true);
        }

        try
        {
            logger.LogInformationEvent("feed-action", "attempting_repost",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            // Step 1: Click the repost button to open dropdown
            await context.Page.ClickInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
                LinkedInFeedSelectors.Repost.Button,
                cancellationToken);

            await context.Page.WaitAsync(500, cancellationToken);

            // Step 2: Wait for dropdown to appear
            var dropdownVisible = await context.Page.IsVisibleAsync(
                LinkedInFeedSelectors.Repost.DropdownMenu,
                cancellationToken);

            if (!dropdownVisible)
            {
                logger.LogWarningEvent("feed-action", "repost_dropdown_not_visible",
                    ("PostIndex", context.PostIndex));

                return new FeedActionResult(
                    Success: false,
                    ActionName: Name,
                    Error: "Repost dropdown did not appear");
            }

            // Step 3: Click the "Repost" option (instant repost)
            // Find and click the dropdown item that contains "Repost" text but not "with your thoughts"
            await context.Page.ClickAsync(
                LinkedInFeedSelectors.Repost.InstantRepostButton,
                cancellationToken);

            _currentCount++;
            await context.Page.WaitAsync(1000, cancellationToken);

            logger.LogInformationEvent("feed-action", "reposted",
                ("PostIndex", context.PostIndex),
                ("TotalReposts", _currentCount),
                ("MaxReposts", GetMaxCount(context.Config)));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: $"Reposted ({_currentCount}/{GetMaxCount(context.Config)})");
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("feed-action", "repost_failed",
                ("PostIndex", context.PostIndex),
                ("Error", ex.Message));

            // Try to close any open dropdown
            try
            {
                await context.Page.EvaluateAsync("document.body.click()", cancellationToken);
            }
            catch { }

            return new FeedActionResult(
                Success: false,
                ActionName: Name,
                Error: ex.Message);
        }
    }
}

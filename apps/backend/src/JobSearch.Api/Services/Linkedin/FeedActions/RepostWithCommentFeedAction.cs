using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Feed action for reposting with a comment/thoughts.
/// Opens the repost dropdown, clicks "Repost with your thoughts",
/// fills the comment modal, and posts.
/// </summary>
public class RepostWithCommentFeedAction(IStructuredLogger<RepostWithCommentFeedAction> logger) : IFeedAction
{
    private int _currentCount;
    private int _templateIndex;

    public string Name => "RepostWithComment";
    public int Priority => 30;

    public bool IsEnabled(LinkedInFeedConfiguration config) =>
        config.ShareWithCommentEnabled;

    public ActionExecutionMode GetMode(LinkedInFeedConfiguration config) =>
        config.ShareWithCommentMode;

    public int GetCurrentCount() => _currentCount;

    public int GetMaxCount(LinkedInFeedConfiguration config) =>
        config.MaxSharesPerSession;

    public Task<bool> IsAlreadyPerformedAsync(FeedActionContext context, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    public async Task<FeedActionResult> ExecuteAsync(FeedActionContext context, CancellationToken cancellationToken)
    {
        var mode = GetMode(context.Config);

        // If no templates configured, always require approval
        if (context.Config.ShareWithCommentTemplates.Count == 0)
        {
            logger.LogInformationEvent("feed-action", "repost_with_comment_no_templates",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: "Post saved for approval (no comment templates configured)",
                RequiresApproval: true);
        }

        if (mode == ActionExecutionMode.RequireApproval)
        {
            logger.LogInformationEvent("feed-action", "repost_with_comment_pending_approval",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: "Post saved for approval (repost with comment)",
                RequiresApproval: true);
        }

        try
        {
            logger.LogInformationEvent("feed-action", "attempting_repost_with_comment",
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

            // Step 3: Click "Repost with your thoughts" option
            // Find dropdown items and click the one with matching text
            var dropdownItems = await context.Page.GetAllTextContentsAsync(
                LinkedInFeedSelectors.Repost.DropdownItem,
                cancellationToken);

            var withThoughtsIndex = dropdownItems
                .Select((text, idx) => (text, idx))
                .FirstOrDefault(x => x.text.Contains(LinkedInFeedSelectors.Repost.WithThoughtsText, StringComparison.OrdinalIgnoreCase))
                .idx;

            await context.Page.ClickNthAsync(
                LinkedInFeedSelectors.Repost.DropdownItem,
                withThoughtsIndex,
                cancellationToken);

            await context.Page.WaitAsync(800, cancellationToken);

            // Step 4: Wait for modal to appear
            var modalVisible = await context.Page.IsVisibleAsync(
                LinkedInFeedSelectors.Modal.Container,
                cancellationToken);

            if (!modalVisible)
            {
                logger.LogWarningEvent("feed-action", "share_modal_not_visible",
                    ("PostIndex", context.PostIndex));

                return new FeedActionResult(
                    Success: false,
                    ActionName: Name,
                    Error: "Share modal did not appear");
            }

            // Step 5: Get comment template (rotate through templates)
            var template = GetNextTemplate(context.Config);

            logger.LogInformationEvent("feed-action", "filling_share_comment",
                ("PostIndex", context.PostIndex),
                ("Template", template.Length > 50 ? template[..50] + "..." : template));

            // Step 6: Fill the text editor
            await context.Page.FillAsync(
                LinkedInFeedSelectors.Modal.ShareTextEditor,
                template,
                cancellationToken);

            await context.Page.WaitAsync(500, cancellationToken);

            // Step 7: Click the Post button
            var postButtonVisible = await context.Page.IsVisibleAsync(
                LinkedInFeedSelectors.Modal.SharePostButton,
                cancellationToken);

            var buttonSelector = postButtonVisible
                ? LinkedInFeedSelectors.Modal.SharePostButton
                : LinkedInFeedSelectors.Modal.SharePostButtonAlt;

            await context.Page.ClickAsync(buttonSelector, cancellationToken);

            _currentCount++;
            await context.Page.WaitAsync(1500, cancellationToken);

            logger.LogInformationEvent("feed-action", "reposted_with_comment",
                ("PostIndex", context.PostIndex),
                ("TotalReposts", _currentCount),
                ("MaxReposts", GetMaxCount(context.Config)));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: $"Reposted with comment ({_currentCount}/{GetMaxCount(context.Config)})");
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("feed-action", "repost_with_comment_failed",
                ("PostIndex", context.PostIndex),
                ("Error", ex.Message));

            // Try to close any open modal
            try
            {
                await context.Page.ClickAsync(LinkedInFeedSelectors.Modal.DismissButton, cancellationToken);
            }
            catch { }

            return new FeedActionResult(
                Success: false,
                ActionName: Name,
                Error: ex.Message);
        }
    }

    private string GetNextTemplate(LinkedInFeedConfiguration config)
    {
        var templates = config.ShareWithCommentTemplates;
        if (templates.Count == 0) return "";

        var template = templates[_templateIndex % templates.Count];
        _templateIndex++;
        return template;
    }
}

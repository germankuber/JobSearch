using JobSearch.Api.Interfaces;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Feed action for commenting on posts directly.
/// Opens the comment section, fills the comment, and submits.
/// </summary>
public class CommentFeedAction(IStructuredLogger<CommentFeedAction> logger) : IFeedAction
{
    private int _currentCount;
    private int _templateIndex;

    public string Name => "Comment";
    public int Priority => 15;

    public bool IsEnabled(LinkedInFeedConfiguration config) =>
        config.CommentEnabled;

    public ActionExecutionMode GetMode(LinkedInFeedConfiguration config) =>
        config.CommentMode;

    public int GetCurrentCount() => _currentCount;

    public int GetMaxCount(LinkedInFeedConfiguration config) =>
        config.MaxCommentsPerSession;

    public Task<bool> IsAlreadyPerformedAsync(FeedActionContext context, CancellationToken cancellationToken) =>
        Task.FromResult(false);

    public async Task<FeedActionResult> ExecuteAsync(FeedActionContext context, CancellationToken cancellationToken)
    {
        var mode = GetMode(context.Config);

        // If no templates configured, always require approval
        if (context.Config.CommentTemplates.Count == 0)
        {
            logger.LogInformationEvent("feed-action", "comment_no_templates",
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
            logger.LogInformationEvent("feed-action", "comment_pending_approval",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: "Post saved for approval (comment)",
                RequiresApproval: true);
        }

        try
        {
            logger.LogInformationEvent("feed-action", "attempting_comment",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            // Step 1: Click the comment button to open comment section
            await context.Page.ClickInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
                LinkedInFeedSelectors.Comment.Button,
                cancellationToken);

            await context.Page.WaitAsync(800, cancellationToken);

            // Step 2: Wait for comment box to appear
            var commentBoxVisible = await context.Page.IsVisibleAsync(
                LinkedInFeedSelectors.Comment.TextArea,
                cancellationToken);

            if (!commentBoxVisible)
            {
                logger.LogWarningEvent("feed-action", "comment_box_not_visible",
                    ("PostIndex", context.PostIndex));

                return new FeedActionResult(
                    Success: false,
                    ActionName: Name,
                    Error: "Comment box did not appear");
            }

            // Step 3: Get comment template (rotate through templates)
            var template = GetNextTemplate(context.Config);

            logger.LogInformationEvent("feed-action", "filling_comment",
                ("PostIndex", context.PostIndex),
                ("Template", template.Length > 50 ? template[..50] + "..." : template));

            // Step 4: Fill the comment text area
            await context.Page.FillAsync(
                LinkedInFeedSelectors.Comment.TextArea,
                template,
                cancellationToken);

            await context.Page.WaitAsync(500, cancellationToken);

            // Step 5: Click the submit button
            await context.Page.ClickAsync(
                LinkedInFeedSelectors.Comment.SubmitButton,
                cancellationToken);

            _currentCount++;
            await context.Page.WaitAsync(1000, cancellationToken);

            logger.LogInformationEvent("feed-action", "commented",
                ("PostIndex", context.PostIndex),
                ("TotalComments", _currentCount),
                ("MaxComments", GetMaxCount(context.Config)));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: $"Commented ({_currentCount}/{GetMaxCount(context.Config)})");
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("feed-action", "comment_failed",
                ("PostIndex", context.PostIndex),
                ("Error", ex.Message));

            return new FeedActionResult(
                Success: false,
                ActionName: Name,
                Error: ex.Message);
        }
    }

    private string GetNextTemplate(LinkedInFeedConfiguration config)
    {
        var templates = config.CommentTemplates;
        if (templates.Count == 0) return "";

        var template = templates[_templateIndex % templates.Count];
        _templateIndex++;
        return template;
    }
}

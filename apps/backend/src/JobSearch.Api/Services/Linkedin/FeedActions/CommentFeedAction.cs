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

        // Check if we have a comment to post (AI generated or templates)
        var hasAiComment = !string.IsNullOrWhiteSpace(context.AiGeneratedComment);
        var hasTemplates = context.Config.CommentTemplates.Count > 0;

        // If no AI comment and no templates configured, require approval
        if (!hasAiComment && !hasTemplates)
        {
            logger.LogInformationEvent("feed-action", "comment_no_content",
                ("PostIndex", context.PostIndex),
                ("PostUrn", context.PostUrn ?? "unknown"));

            return new FeedActionResult(
                Success: true,
                ActionName: Name,
                Message: "Post saved for approval (no AI comment or templates configured)",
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
                ("PostUrn", context.PostUrn ?? "unknown"),
                ("HasAiComment", !string.IsNullOrWhiteSpace(context.AiGeneratedComment)));

            // Step 1: Click the comment button to open comment section
            logger.LogInformationEvent("feed-action", "clicking_comment_button",
                ("PostIndex", context.PostIndex),
                ("Selector", LinkedInFeedSelectors.Comment.Button));

            await context.Page.ClickInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
                LinkedInFeedSelectors.Comment.Button,
                cancellationToken);

            // Wait longer for comment section to load
            await context.Page.WaitAsync(1500, cancellationToken);

            // Step 2: Wait for comment box to appear (scoped to the specific post)
            logger.LogInformationEvent("feed-action", "checking_comment_box",
                ("PostIndex", context.PostIndex),
                ("TextAreaSelector", LinkedInFeedSelectors.Comment.TextArea));

            var commentBoxVisible = await context.Page.IsVisibleFirstInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
                LinkedInFeedSelectors.Comment.TextArea,
                cancellationToken);

            if (!commentBoxVisible)
            {
                // Try waiting a bit more
                await context.Page.WaitAsync(1000, cancellationToken);
                commentBoxVisible = await context.Page.IsVisibleFirstInsideNthAsync(
                    LinkedInFeedSelectors.Feed.Post,
                    context.PostIndex,
                    LinkedInFeedSelectors.Comment.TextArea,
                    cancellationToken);
            }

            if (!commentBoxVisible)
            {
                logger.LogWarningEvent("feed-action", "comment_box_not_visible",
                    ("PostIndex", context.PostIndex),
                    ("TextAreaSelector", LinkedInFeedSelectors.Comment.TextArea));

                return new FeedActionResult(
                    Success: false,
                    ActionName: Name,
                    Error: "Comment box did not appear");
            }

            // Step 3: Get comment text (prefer AI generated, fallback to templates)
            var commentText = !string.IsNullOrWhiteSpace(context.AiGeneratedComment)
                ? context.AiGeneratedComment
                : GetNextTemplate(context.Config);

            var commentSource = !string.IsNullOrWhiteSpace(context.AiGeneratedComment) ? "AI" : "Template";

            logger.LogInformationEvent("feed-action", "filling_comment",
                ("PostIndex", context.PostIndex),
                ("Source", commentSource),
                ("Comment", commentText.Length > 50 ? commentText[..50] + "..." : commentText));

            // Step 4: Fill the comment text area (scoped to the specific post, using First to handle multiple editors)
            await context.Page.FillFirstInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
                LinkedInFeedSelectors.Comment.TextArea,
                commentText,
                cancellationToken);

            await context.Page.WaitAsync(500, cancellationToken);

            // Step 5: Click the submit button to post the comment (scoped to the specific post)
            logger.LogInformationEvent("feed-action", "submitting_comment",
                ("PostIndex", context.PostIndex),
                ("Method", "ClickSubmitButton"),
                ("Selector", LinkedInFeedSelectors.Comment.SubmitButton));

            await context.Page.ClickFirstInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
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

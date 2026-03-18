using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.AI;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Feed action for commenting on posts directly.
/// Opens the comment section, fills the comment, and submits.
/// Supports replying to the best comment (most reactions) when enabled.
/// </summary>
public class CommentFeedAction(
    IStructuredLogger<CommentFeedAction> logger,
    ILinkedInFeedAiService aiService) : IFeedAction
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
            // Log the decision for debugging
            logger.LogInformationEvent("feed-action", "comment_mode_decision",
                ("PostIndex", context.PostIndex),
                ("CommentOnBestResponse", context.Config.CommentOnBestResponse),
                ("HasAiComment", hasAiComment),
                ("HasTemplates", hasTemplates));

            // Check if we should reply to the best comment instead of posting directly
            if (context.Config.CommentOnBestResponse)
            {
                return await ExecuteReplyToBestCommentAsync(context, hasAiComment, cancellationToken);
            }

            return await ExecuteDirectCommentAsync(context, hasAiComment, cancellationToken);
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

    private async Task<FeedActionResult> ExecuteDirectCommentAsync(
        FeedActionContext context,
        bool hasAiComment,
        CancellationToken cancellationToken)
    {
        logger.LogInformationEvent("feed-action", "attempting_comment",
            ("PostIndex", context.PostIndex),
            ("PostUrn", context.PostUrn ?? "unknown"),
            ("HasAiComment", hasAiComment));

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
        var commentText = hasAiComment
            ? context.AiGeneratedComment!
            : GetNextTemplate(context.Config);

        var commentSource = hasAiComment ? "AI" : "Template";

        logger.LogInformationEvent("feed-action", "filling_comment",
            ("PostIndex", context.PostIndex),
            ("Source", commentSource),
            ("Comment", commentText.Length > 50 ? commentText[..50] + "..." : commentText));

        // Step 4: Type the comment text character by character for human-like behavior
        await context.Page.TypeHumanLikeFirstInsideNthAsync(
            LinkedInFeedSelectors.Feed.Post,
            context.PostIndex,
            LinkedInFeedSelectors.Comment.TextArea,
            commentText,
            cancellationToken: cancellationToken);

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

    private async Task<FeedActionResult> ExecuteReplyToBestCommentAsync(
        FeedActionContext context,
        bool hasAiComment,
        CancellationToken cancellationToken)
    {
        logger.LogInformationEvent("feed-action", "attempting_reply_to_best_comment",
            ("PostIndex", context.PostIndex),
            ("PostUrn", context.PostUrn ?? "unknown"));

        // Step 1: Click the comment button to open comment section and load comments
        await context.Page.ClickInsideNthAsync(
            LinkedInFeedSelectors.Feed.Post,
            context.PostIndex,
            LinkedInFeedSelectors.Comment.Button,
            cancellationToken);

        await context.Page.WaitAsync(2000, cancellationToken);

        // Step 2: Find all comments and their reaction counts, plus extract best comment info
        var (bestCommentIndex, bestCommentText, bestCommentAuthor, bestReactionCount) =
            await FindBestCommentWithContentAsync(context, cancellationToken);

        if (bestCommentIndex < 0)
        {
            // No comments found OR no comments have reactions, fall back to direct comment
            logger.LogInformationEvent("feed-action", "fallback_to_direct_comment",
                ("PostIndex", context.PostIndex),
                ("Reason", "No comments with reactions found"));

            return await ExecuteDirectCommentAsync(context, hasAiComment, cancellationToken);
        }

        logger.LogInformationEvent("feed-action", "found_best_comment",
            ("PostIndex", context.PostIndex),
            ("BestCommentIndex", bestCommentIndex),
            ("BestReactionCount", bestReactionCount),
            ("BestCommentAuthor", bestCommentAuthor ?? "unknown"),
            ("BestCommentTextLength", bestCommentText?.Length ?? 0));

        // Step 3: Click reply on the best comment
        var replyButtonSelector = $"{LinkedInFeedSelectors.Feed.Post}:nth-of-type({context.PostIndex + 1}) {LinkedInFeedSelectors.Comment.Item}:nth-of-type({bestCommentIndex + 1}) {LinkedInFeedSelectors.Comment.ReplyButton}";

        var replyButtonVisible = await context.Page.IsVisibleAsync(replyButtonSelector, cancellationToken);
        if (!replyButtonVisible)
        {
            logger.LogWarningEvent("feed-action", "reply_button_not_visible",
                ("PostIndex", context.PostIndex),
                ("CommentIndex", bestCommentIndex));

            // Fall back to direct comment
            return await ExecuteDirectCommentAsync(context, hasAiComment, cancellationToken);
        }

        await context.Page.ClickAsync(replyButtonSelector, cancellationToken);

        await context.Page.WaitAsync(1500, cancellationToken);

        // Step 4: Wait for reply text area to appear
        var replyBoxVisible = await context.Page.IsVisibleAsync(
            LinkedInFeedSelectors.Comment.ReplyTextArea,
            cancellationToken);

        if (!replyBoxVisible)
        {
            await context.Page.WaitAsync(1000, cancellationToken);
            replyBoxVisible = await context.Page.IsVisibleAsync(
                LinkedInFeedSelectors.Comment.ReplyTextArea,
                cancellationToken);
        }

        if (!replyBoxVisible)
        {
            logger.LogWarningEvent("feed-action", "reply_box_not_visible",
                ("PostIndex", context.PostIndex),
                ("CommentIndex", bestCommentIndex));

            return new FeedActionResult(
                Success: false,
                ActionName: Name,
                Error: "Reply box did not appear");
        }

        // Step 5: Generate contextual reply using AI or fallback to templates
        string replyText;
        string replySource;

        // Try to generate AI reply with full context (post + comment)
        var hasAiInstructions = context.Config.AiCommentEnabled &&
                                !string.IsNullOrWhiteSpace(context.Config.AiCommentInstructions);

        if (hasAiInstructions && !string.IsNullOrWhiteSpace(bestCommentText) && !string.IsNullOrWhiteSpace(context.PostText))
        {
            try
            {
                logger.LogInformationEvent("feed-action", "generating_contextual_reply",
                    ("PostIndex", context.PostIndex),
                    ("CommentIndex", bestCommentIndex),
                    ("PostTextLength", context.PostText.Length),
                    ("CommentTextLength", bestCommentText.Length));

                replyText = await aiService.GenerateCommentReplyAsync(
                    context.PostText,
                    bestCommentText,
                    bestCommentAuthor,
                    context.Config.AiCommentInstructions!,
                    cancellationToken);

                replySource = "AI-Contextual";

                logger.LogInformationEvent("feed-action", "contextual_reply_generated",
                    ("PostIndex", context.PostIndex),
                    ("ReplyLength", replyText.Length));
            }
            catch (Exception ex)
            {
                logger.LogWarningEvent("feed-action", "contextual_reply_generation_failed",
                    ("PostIndex", context.PostIndex),
                    ("Error", ex.Message));

                // Fallback to pre-generated AI comment or templates
                replyText = hasAiComment ? context.AiGeneratedComment! : GetNextTemplate(context.Config);
                replySource = hasAiComment ? "AI-Pregenerated" : "Template";
            }
        }
        else if (hasAiComment)
        {
            // Use pre-generated comment if no contextual generation possible
            replyText = context.AiGeneratedComment!;
            replySource = "AI-Pregenerated";
        }
        else
        {
            // Fallback to templates
            replyText = GetNextTemplate(context.Config);
            replySource = "Template";
        }

        logger.LogInformationEvent("feed-action", "filling_reply",
            ("PostIndex", context.PostIndex),
            ("CommentIndex", bestCommentIndex),
            ("Source", replySource),
            ("Reply", replyText.Length > 50 ? replyText[..50] + "..." : replyText));

        // Type using FillAsync since we don't have a TypeHumanLikeAsync for global selectors
        await context.Page.FillAsync(
            LinkedInFeedSelectors.Comment.ReplyTextArea,
            replyText,
            cancellationToken);

        await context.Page.WaitAsync(500, cancellationToken);

        // Step 6: Submit the reply
        await context.Page.ClickAsync(
            LinkedInFeedSelectors.Comment.ReplySubmitButton,
            cancellationToken);

        _currentCount++;
        await context.Page.WaitAsync(1000, cancellationToken);

        logger.LogInformationEvent("feed-action", "replied_to_best_comment",
            ("PostIndex", context.PostIndex),
            ("CommentIndex", bestCommentIndex),
            ("Source", replySource),
            ("TotalComments", _currentCount),
            ("MaxComments", GetMaxCount(context.Config)));

        return new FeedActionResult(
            Success: true,
            ActionName: Name,
            Message: $"Replied to best comment ({_currentCount}/{GetMaxCount(context.Config)})");
    }

    private async Task<(int Index, string? Text, string? Author, int ReactionCount)> FindBestCommentWithContentAsync(
        FeedActionContext context,
        CancellationToken cancellationToken)
    {
        // Get all comments within this post
        var postSelector = $"{LinkedInFeedSelectors.Feed.Post}:nth-of-type({context.PostIndex + 1})";
        var commentSelector = $"{postSelector} {LinkedInFeedSelectors.Comment.Item}";

        var commentCount = await context.Page.CountAsync(commentSelector, cancellationToken);

        if (commentCount == 0)
        {
            logger.LogInformationEvent("feed-action", "no_comments_on_post",
                ("PostIndex", context.PostIndex));
            return (-1, null, null, 0);
        }

        logger.LogInformationEvent("feed-action", "found_comments",
            ("PostIndex", context.PostIndex),
            ("CommentCount", commentCount));

        var bestIndex = 0;
        var bestReactionCount = 0;

        for (var i = 0; i < commentCount; i++)
        {
            var reactionButtonSelector = $"{commentSelector}:nth-of-type({i + 1}) {LinkedInFeedSelectors.Comment.ReactionButton}";

            // First check if the reaction button exists (comments with 0 reactions may not have this element)
            var reactionButtonCount = await context.Page.CountAsync(reactionButtonSelector, cancellationToken);

            var reactionCount = 0;
            string? reactionText = null;

            if (reactionButtonCount > 0)
            {
                reactionText = await context.Page.GetTextContentAsync(reactionButtonSelector, cancellationToken);
                reactionCount = ParseReactionCount(reactionText);
            }

            logger.LogInformationEvent("feed-action", "comment_reaction_count",
                ("PostIndex", context.PostIndex),
                ("CommentIndex", i),
                ("ReactionButtonFound", reactionButtonCount > 0),
                ("ReactionText", reactionText ?? "null"),
                ("ParsedCount", reactionCount));

            if (reactionCount > bestReactionCount)
            {
                bestReactionCount = reactionCount;
                bestIndex = i;
            }
        }

        // If no comments have reactions, return -1 to signal fallback to direct comment
        if (bestReactionCount == 0)
        {
            logger.LogInformationEvent("feed-action", "no_comments_with_reactions",
                ("PostIndex", context.PostIndex),
                ("CommentCount", commentCount));
            return (-1, null, null, 0);
        }

        // Extract the best comment's text and author
        var bestCommentBaseSelector = $"{commentSelector}:nth-of-type({bestIndex + 1})";

        var commentTextSelector = $"{bestCommentBaseSelector} {LinkedInFeedSelectors.Comment.ItemContent}";
        var commentAuthorSelector = $"{bestCommentBaseSelector} {LinkedInFeedSelectors.Comment.ItemAuthor}";

        // Check if elements exist before getting text
        var textCount = await context.Page.CountAsync(commentTextSelector, cancellationToken);
        var authorCount = await context.Page.CountAsync(commentAuthorSelector, cancellationToken);

        var bestCommentText = textCount > 0
            ? await context.Page.GetTextContentAsync(commentTextSelector, cancellationToken)
            : null;
        var bestCommentAuthor = authorCount > 0
            ? await context.Page.GetTextContentAsync(commentAuthorSelector, cancellationToken)
            : null;

        // Clean up the text
        bestCommentText = bestCommentText?.Trim();
        bestCommentAuthor = bestCommentAuthor?.Trim();

        logger.LogInformationEvent("feed-action", "best_comment_selected",
            ("PostIndex", context.PostIndex),
            ("BestCommentIndex", bestIndex),
            ("BestReactionCount", bestReactionCount),
            ("BestCommentAuthor", bestCommentAuthor ?? "unknown"),
            ("BestCommentTextLength", bestCommentText?.Length ?? 0));

        return (bestIndex, bestCommentText, bestCommentAuthor, bestReactionCount);
    }

    private static int ParseReactionCount(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        // The text might be like "5 reactions" or just "5"
        var digits = new string(text.Where(char.IsDigit).ToArray());

        return int.TryParse(digits, out var count) ? count : 0;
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

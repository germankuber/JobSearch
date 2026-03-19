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

        // Step 2: Load ALL comments by clicking "Load more comments" repeatedly
        await LoadAllCommentsAsync(context, cancellationToken);

        // Step 3: Find all comments and their reaction counts using JavaScript for accuracy
        var (bestCommentIndex, bestCommentText, bestCommentAuthor, bestReactionCount) =
            await FindBestCommentWithJavaScriptAsync(context, cancellationToken);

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

        // Step 4: Click reply on the best comment using JavaScript for accuracy
        var replyClicked = await ClickReplyButtonOnCommentAsync(context, bestCommentIndex, cancellationToken);

        if (!replyClicked)
        {
            logger.LogWarningEvent("feed-action", "reply_button_click_failed",
                ("PostIndex", context.PostIndex),
                ("CommentIndex", bestCommentIndex));

            // Fall back to direct comment
            return await ExecuteDirectCommentAsync(context, hasAiComment, cancellationToken);
        }

        await context.Page.WaitAsync(1500, cancellationToken);

        // Step 5: Wait for reply text area to appear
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

        // Step 6: Generate contextual reply using AI or fallback to templates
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

        // Step 7: Click on the reply text area to focus it, then type human-like
        await context.Page.ClickAsync(LinkedInFeedSelectors.Comment.ReplyTextArea, cancellationToken);
        await context.Page.WaitAsync(300, cancellationToken);

        // Use JavaScript to set content in Quill editor (same approach as post publishing)
        var escapedContent = replyText
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "");

        await context.Page.EvaluateAsync($@"
            const editor = document.querySelector(""{LinkedInFeedSelectors.Comment.ReplyTextArea}"");
            if (editor) {{
                editor.innerHTML = ""{escapedContent}"".split('\\n').map(line => '<p>' + (line || '<br>') + '</p>').join('');
                editor.dispatchEvent(new Event('input', {{ bubbles: true }}));
            }}
        ", cancellationToken);

        await context.Page.WaitAsync(500, cancellationToken);

        // Step 8: Submit the reply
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

    /// <summary>
    /// Loads all comments by clicking "Load more comments" button repeatedly until no more comments to load.
    /// </summary>
    private async Task LoadAllCommentsAsync(FeedActionContext context, CancellationToken cancellationToken)
    {
        const int maxIterations = 10; // Safety limit to prevent infinite loops
        var iteration = 0;

        while (iteration < maxIterations)
        {
            // Check if "Load more comments" button is visible within the post
            var loadMoreVisible = await context.Page.IsVisibleFirstInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
                LinkedInFeedSelectors.Comment.LoadMoreButton,
                cancellationToken);

            if (!loadMoreVisible)
            {
                logger.LogInformationEvent("feed-action", "all_comments_loaded",
                    ("PostIndex", context.PostIndex),
                    ("Iterations", iteration));
                break;
            }

            logger.LogInformationEvent("feed-action", "loading_more_comments",
                ("PostIndex", context.PostIndex),
                ("Iteration", iteration + 1));

            // Click "Load more comments"
            await context.Page.ClickFirstInsideNthAsync(
                LinkedInFeedSelectors.Feed.Post,
                context.PostIndex,
                LinkedInFeedSelectors.Comment.LoadMoreButton,
                cancellationToken);

            // Wait for comments to load
            await context.Page.WaitAsync(2000, cancellationToken);
            iteration++;
        }

        if (iteration >= maxIterations)
        {
            logger.LogWarningEvent("feed-action", "load_more_comments_max_iterations",
                ("PostIndex", context.PostIndex),
                ("MaxIterations", maxIterations));
        }
    }

    /// <summary>
    /// Uses JavaScript to accurately find the comment with most reactions within the specific post.
    /// This avoids CSS :nth-of-type selector issues.
    /// </summary>
    private async Task<(int Index, string? Text, string? Author, int ReactionCount)> FindBestCommentWithJavaScriptAsync(
        FeedActionContext context,
        CancellationToken cancellationToken)
    {
        // Use JavaScript to find best comment - more reliable than CSS selectors
        var jsScript = $@"
            (() => {{
                const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
                const post = posts[{context.PostIndex}];
                if (!post) return JSON.stringify({{ index: -1, text: null, author: null, reactionCount: 0, totalComments: 0 }});

                const comments = post.querySelectorAll('{LinkedInFeedSelectors.Comment.Item}');
                if (comments.length === 0) return JSON.stringify({{ index: -1, text: null, author: null, reactionCount: 0, totalComments: 0 }});

                let bestIndex = -1;
                let bestReactionCount = 0;
                let bestText = null;
                let bestAuthor = null;

                comments.forEach((comment, index) => {{
                    // Find reaction button within this comment
                    const reactionBtn = comment.querySelector('{LinkedInFeedSelectors.Comment.ReactionButton}');
                    if (reactionBtn) {{
                        // Extract the number from the button text
                        const text = reactionBtn.textContent || '';
                        const match = text.match(/\\d+/);
                        const count = match ? parseInt(match[0], 10) : 0;

                        if (count > bestReactionCount) {{
                            bestReactionCount = count;
                            bestIndex = index;

                            // Get comment text
                            const contentEl = comment.querySelector('{LinkedInFeedSelectors.Comment.ItemContent}');
                            bestText = contentEl ? contentEl.textContent.trim() : null;

                            // Get author name
                            const authorEl = comment.querySelector('{LinkedInFeedSelectors.Comment.ItemAuthor}');
                            bestAuthor = authorEl ? authorEl.textContent.trim() : null;
                        }}
                    }}
                }});

                return JSON.stringify({{
                    index: bestIndex,
                    text: bestText,
                    author: bestAuthor,
                    reactionCount: bestReactionCount,
                    totalComments: comments.length
                }});
            }})()
        ";

        var resultJson = await context.Page.EvaluateAsync<string>(jsScript, cancellationToken);

        logger.LogInformationEvent("feed-action", "find_best_comment_js_result",
            ("PostIndex", context.PostIndex),
            ("Result", resultJson ?? "null"));

        if (string.IsNullOrEmpty(resultJson))
            return (-1, null, null, 0);

        try
        {
            var result = System.Text.Json.JsonSerializer.Deserialize<BestCommentResult>(resultJson);
            if (result == null)
                return (-1, null, null, 0);

            logger.LogInformationEvent("feed-action", "best_comment_found",
                ("PostIndex", context.PostIndex),
                ("BestIndex", result.Index),
                ("ReactionCount", result.ReactionCount),
                ("TotalComments", result.TotalComments));

            return (result.Index, result.Text, result.Author, result.ReactionCount);
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("feed-action", "parse_best_comment_failed",
                ("PostIndex", context.PostIndex),
                ("Error", ex.Message),
                ("Json", resultJson));
            return (-1, null, null, 0);
        }
    }

    /// <summary>
    /// Clicks the reply button on a specific comment using JavaScript for accuracy.
    /// </summary>
    private async Task<bool> ClickReplyButtonOnCommentAsync(
        FeedActionContext context,
        int commentIndex,
        CancellationToken cancellationToken)
    {
        var jsScript = $@"
            (() => {{
                const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
                const post = posts[{context.PostIndex}];
                if (!post) return false;

                const comments = post.querySelectorAll('{LinkedInFeedSelectors.Comment.Item}');
                const comment = comments[{commentIndex}];
                if (!comment) return false;

                const replyBtn = comment.querySelector('{LinkedInFeedSelectors.Comment.ReplyButton}');
                if (!replyBtn) return false;

                replyBtn.click();
                return true;
            }})()
        ";

        var clicked = await context.Page.EvaluateAsync<bool>(jsScript, cancellationToken);

        logger.LogInformationEvent("feed-action", "reply_button_click_result",
            ("PostIndex", context.PostIndex),
            ("CommentIndex", commentIndex),
            ("Clicked", clicked));

        return clicked;
    }

    private record BestCommentResult(int Index, string? Text, string? Author, int ReactionCount, int TotalComments);

    private string GetNextTemplate(LinkedInFeedConfiguration config)
    {
        var templates = config.CommentTemplates;
        if (templates.Count == 0) return "";

        var template = templates[_templateIndex % templates.Count];
        _templateIndex++;
        return template;
    }
}

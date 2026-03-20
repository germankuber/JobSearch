using JobSearch.Infrastructure.Logging;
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

        // Step 4: Count editors BEFORE clicking reply
        var editorCountBefore = await CountEditorsInPostAsync(context, cancellationToken);

        logger.LogInformationEvent("feed-action", "editors_before_reply",
            ("PostIndex", context.PostIndex),
            ("EditorCount", editorCountBefore));

        // Step 5: Click reply on the best comment
        var replyClicked = await ClickReplyButtonOnCommentAsync(context, bestCommentIndex, cancellationToken);

        if (!replyClicked)
        {
            logger.LogWarningEvent("feed-action", "reply_button_click_failed",
                ("PostIndex", context.PostIndex),
                ("CommentIndex", bestCommentIndex));

            return await ExecuteDirectCommentAsync(context, hasAiComment, cancellationToken);
        }

        await context.Page.WaitAsync(2000, cancellationToken);

        // Step 6: Find the NEW editor that appeared (the reply box)
        var replyEditorIndex = await FindNewEditorIndexAsync(context, editorCountBefore, cancellationToken);

        if (replyEditorIndex < 0)
        {
            // Try waiting more
            await context.Page.WaitAsync(1500, cancellationToken);
            replyEditorIndex = await FindNewEditorIndexAsync(context, editorCountBefore, cancellationToken);
        }

        if (replyEditorIndex < 0)
        {
            logger.LogWarningEvent("feed-action", "reply_editor_not_found",
                ("PostIndex", context.PostIndex),
                ("CommentIndex", bestCommentIndex),
                ("EditorCountBefore", editorCountBefore));

            return await ExecuteDirectCommentAsync(context, hasAiComment, cancellationToken);
        }

        logger.LogInformationEvent("feed-action", "reply_editor_found",
            ("PostIndex", context.PostIndex),
            ("ReplyEditorIndex", replyEditorIndex));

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
            ("ReplyEditorIndex", replyEditorIndex),
            ("Source", replySource),
            ("Reply", replyText.Length > 50 ? replyText[..50] + "..." : replyText));

        // Step 8: Fill the reply editor by its index (the new editor that appeared)
        var fillSuccess = await FillEditorByIndexAsync(context, replyEditorIndex, replyText, cancellationToken);

        if (!fillSuccess)
        {
            logger.LogWarningEvent("feed-action", "fill_reply_failed",
                ("PostIndex", context.PostIndex),
                ("ReplyEditorIndex", replyEditorIndex));

            return new FeedActionResult(
                Success: false,
                ActionName: Name,
                Error: "Failed to fill reply text area");
        }

        await context.Page.WaitAsync(500, cancellationToken);

        // Step 9: Submit the reply by clicking the submit button near the reply editor
        var submitSuccess = await ClickSubmitButtonNearEditorAsync(context, replyEditorIndex, cancellationToken);

        if (!submitSuccess)
        {
            // Fallback to global selector
            logger.LogInformationEvent("feed-action", "submit_reply_fallback",
                ("PostIndex", context.PostIndex));

            await context.Page.ClickAsync(
                LinkedInFeedSelectors.Comment.ReplySubmitButton,
                cancellationToken);
        }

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
        // Use JavaScript to find best comment - try multiple selectors for reaction count
        var jsScript = $@"
            (() => {{
                const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
                const post = posts[{context.PostIndex}];
                if (!post) return JSON.stringify({{ index: -1, text: null, author: null, reactionCount: 0, totalComments: 0, debug: 'post not found' }});

                const comments = post.querySelectorAll('{LinkedInFeedSelectors.Comment.Item}');
                if (comments.length === 0) return JSON.stringify({{ index: -1, text: null, author: null, reactionCount: 0, totalComments: 0, debug: 'no comments found' }});

                let bestIndex = -1;
                let bestReactionCount = 0;
                let bestText = null;
                let bestAuthor = null;
                let debugInfo = [];

                comments.forEach((comment, index) => {{
                    let count = 0;
                    let foundSelector = null;

                    // Try multiple selectors for reaction count
                    const selectors = [
                        'button.comments-comment-social-bar__reactions-count--cr',
                        'button[class*=""reactions-count""]',
                        'span[class*=""reactions-count""]',
                        'button.react-button__trigger[aria-pressed=""true""]',
                        '[class*=""social-bar""] button:first-child'
                    ];

                    for (const selector of selectors) {{
                        const el = comment.querySelector(selector);
                        if (el) {{
                            const text = el.textContent || el.getAttribute('aria-label') || '';
                            const match = text.match(/\\d+/);
                            if (match) {{
                                count = parseInt(match[0], 10);
                                foundSelector = selector;
                                break;
                            }}
                        }}
                    }}

                    // Also check for aria-label with reaction count
                    if (count === 0) {{
                        const allButtons = comment.querySelectorAll('button');
                        allButtons.forEach(btn => {{
                            const ariaLabel = btn.getAttribute('aria-label') || '';
                            const match = ariaLabel.match(/(\\d+)\\s*(reaction|like)/i);
                            if (match && parseInt(match[1], 10) > count) {{
                                count = parseInt(match[1], 10);
                                foundSelector = 'aria-label';
                            }}
                        }});
                    }}

                    debugInfo.push({{ index, count, foundSelector }});

                    if (count > bestReactionCount) {{
                        bestReactionCount = count;
                        bestIndex = index;

                        // Get comment text - try multiple selectors
                        const contentSelectors = [
                            '{LinkedInFeedSelectors.Comment.ItemContent}',
                            'span.comments-comment-item__main-content',
                            'div.comments-comment-item__main-content',
                            '.update-components-text'
                        ];
                        for (const sel of contentSelectors) {{
                            const contentEl = comment.querySelector(sel);
                            if (contentEl) {{
                                bestText = contentEl.textContent.trim();
                                break;
                            }}
                        }}

                        // Get author name
                        const authorEl = comment.querySelector('{LinkedInFeedSelectors.Comment.ItemAuthor}');
                        bestAuthor = authorEl ? authorEl.textContent.trim() : null;
                    }}
                }});

                return JSON.stringify({{
                    index: bestIndex,
                    text: bestText ? bestText.substring(0, 100) : null,
                    author: bestAuthor,
                    reactionCount: bestReactionCount,
                    totalComments: comments.length,
                    debug: debugInfo.slice(0, 5)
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
            var options = new System.Text.Json.JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            var result = System.Text.Json.JsonSerializer.Deserialize<BestCommentResult>(resultJson, options);
            if (result == null)
                return (-1, null, null, 0);

            logger.LogInformationEvent("feed-action", "best_comment_found",
                ("PostIndex", context.PostIndex),
                ("BestIndex", result.Index),
                ("ReactionCount", result.ReactionCount),
                ("TotalComments", result.TotalComments));

            // If no comments have reactions but there are comments, reply to the first one
            if (result.Index < 0 && result.TotalComments > 0)
            {
                logger.LogInformationEvent("feed-action", "no_reactions_using_first_comment",
                    ("PostIndex", context.PostIndex),
                    ("TotalComments", result.TotalComments));
                return (0, null, null, 0); // Reply to first comment
            }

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

    /// <summary>
    /// Fills the reply text area within the specific comment using JavaScript.
    /// Handles LinkedIn's auto-filled "@AuthorName " by selecting all and replacing.
    /// </summary>
    private async Task<bool> FillReplyTextAreaAsync(
        FeedActionContext context,
        int commentIndex,
        string replyText,
        CancellationToken cancellationToken)
    {
        // Escape the reply text for JavaScript string
        var escapedText = replyText
            .Replace("\\", "\\\\")
            .Replace("'", "\\'")
            .Replace("\n", "\\n")
            .Replace("\r", "");

        // Build JavaScript using regular string concatenation to avoid escaping issues
        var postSelector = LinkedInFeedSelectors.Feed.Post;
        var commentSelector = LinkedInFeedSelectors.Comment.Item;

        logger.LogInformationEvent("feed-action", "fill_reply_starting",
            ("PostIndex", context.PostIndex),
            ("CommentIndex", commentIndex),
            ("ReplyTextLength", replyText.Length),
            ("EscapedTextLength", escapedText.Length));

        var jsScript =
            "(() => {" +
            $"  const posts = document.querySelectorAll('{postSelector}');" +
            $"  const post = posts[{context.PostIndex}];" +
            "  if (!post) return { success: false, error: 'Post not found', postCount: document.querySelectorAll('" + postSelector + "').length };" +
            $"  const comments = post.querySelectorAll('{commentSelector}');" +
            $"  const comment = comments[{commentIndex}];" +
            "  if (!comment) return { success: false, error: 'Comment not found', commentCount: comments.length };" +
            "  const replyBox = comment.querySelector('div.comments-comment-box--reply');" +
            "  if (!replyBox) {" +
            "    const allReplyBoxes = comment.querySelectorAll('*');" +
            "    const boxNames = Array.from(allReplyBoxes).map(e => e.className).filter(c => c.includes('reply')).slice(0, 5);" +
            "    return { success: false, error: 'Reply box not found', replyRelatedClasses: boxNames };" +
            "  }" +
            "  const editor = replyBox.querySelector('div.ql-editor[contenteditable=\"true\"]');" +
            "  if (!editor) {" +
            "    return { success: false, error: 'Editor not found', replyBoxInnerHTML: replyBox.innerHTML.substring(0, 300) };" +
            "  }" +
            "  const beforeContent = editor.innerHTML;" +
            "  editor.focus();" +
            "  const selection = window.getSelection();" +
            "  const range = document.createRange();" +
            "  range.selectNodeContents(editor);" +
            "  selection.removeAllRanges();" +
            "  selection.addRange(range);" +
            "  document.execCommand('delete', false, null);" +
            $"  const text = '{escapedText}';" +
            "  const lines = text.split('\\n');" +
            "  const newHTML = lines.map(line => '<p>' + (line || '<br>') + '</p>').join('');" +
            "  editor.innerHTML = newHTML;" +
            "  editor.dispatchEvent(new Event('input', { bubbles: true }));" +
            "  editor.dispatchEvent(new Event('change', { bubbles: true }));" +
            "  const afterContent = editor.innerHTML;" +
            "  return { success: true, error: null, beforeContent: beforeContent.substring(0, 100), afterContent: afterContent.substring(0, 100), contentChanged: beforeContent !== afterContent };" +
            "})()";

        var resultJson = await context.Page.EvaluateAsync<string>(
            $"JSON.stringify({jsScript})",
            cancellationToken);

        logger.LogInformationEvent("feed-action", "fill_reply_result",
            ("PostIndex", context.PostIndex),
            ("CommentIndex", commentIndex),
            ("ResultLength", resultJson?.Length ?? 0),
            ("Result", resultJson?.Length > 500 ? resultJson[..500] + "..." : resultJson ?? "null"));

        if (string.IsNullOrEmpty(resultJson))
            return false;

        try
        {
            var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var result = System.Text.Json.JsonSerializer.Deserialize<FillReplyResult>(resultJson, options);
            if (result?.Success != true)
            {
                logger.LogWarningEvent("feed-action", "fill_reply_js_error",
                    ("PostIndex", context.PostIndex),
                    ("CommentIndex", commentIndex),
                    ("Error", result?.Error ?? "unknown"));
            }
            else
            {
                logger.LogInformationEvent("feed-action", "fill_reply_success",
                    ("PostIndex", context.PostIndex),
                    ("CommentIndex", commentIndex));
            }
            return result?.Success ?? false;
        }
        catch (Exception ex)
        {
            logger.LogWarningEvent("feed-action", "fill_reply_parse_error",
                ("PostIndex", context.PostIndex),
                ("Error", ex.Message),
                ("Json", resultJson));
            return false;
        }
    }

    /// <summary>
    /// Clicks the submit button within the reply box of the specific comment.
    /// </summary>
    private async Task<bool> ClickReplySubmitButtonAsync(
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

                // Find the reply box within this comment (correct class: comments-comment-box--reply)
                const replyBox = comment.querySelector('div.comments-comment-box--reply');
                if (!replyBox) return false;

                // Find the submit button inside the reply box
                const submitBtn = replyBox.querySelector('button.comments-comment-box__submit-button--cr');
                if (!submitBtn) return false;

                submitBtn.click();
                return true;
            }})()
        ";

        var clicked = await context.Page.EvaluateAsync<bool>(jsScript, cancellationToken);

        logger.LogInformationEvent("feed-action", "reply_submit_click_result",
            ("PostIndex", context.PostIndex),
            ("CommentIndex", commentIndex),
            ("Clicked", clicked));

        return clicked;
    }

    /// <summary>
    /// Checks if the reply box is visible within the specific comment using JavaScript.
    /// Searches for any contenteditable editor that appeared after clicking reply.
    /// </summary>
    private async Task<bool> IsReplyBoxVisibleInCommentAsync(
        FeedActionContext context,
        int commentIndex,
        CancellationToken cancellationToken)
    {
        var postSelector = LinkedInFeedSelectors.Feed.Post;
        var commentSelector = LinkedInFeedSelectors.Comment.Item;

        // More flexible search - look for any ql-editor or contenteditable within or near the comment
        var jsScript =
            "(() => {" +
            $"  const posts = document.querySelectorAll('{postSelector}');" +
            $"  const post = posts[{context.PostIndex}];" +
            "  if (!post) return { visible: false, reason: 'post_not_found', postCount: document.querySelectorAll('" + postSelector + "').length };" +
            $"  const comments = post.querySelectorAll('{commentSelector}');" +
            $"  const comment = comments[{commentIndex}];" +
            "  if (!comment) return { visible: false, reason: 'comment_not_found', commentCount: comments.length };" +
            // Try multiple selectors for reply box (correct class is comments-comment-box--reply)
            "  let replyBox = comment.querySelector('div.comments-comment-box--reply');" +
            "  if (!replyBox) replyBox = comment.querySelector('div[class*=\"comment-box--reply\"]');" +
            "  if (!replyBox) replyBox = comment.querySelector('div[class*=\"reply\"]');" +
            // Also check the next sibling element (LinkedIn might put reply box after the comment)
            "  if (!replyBox && comment.nextElementSibling) {" +
            "    const next = comment.nextElementSibling;" +
            "    if (next.querySelector('div.ql-editor[contenteditable=\"true\"]')) replyBox = next;" +
            "  }" +
            // If still not found, search for any new editor in the comments area
            "  if (!replyBox) {" +
            "    const allEditors = post.querySelectorAll('div.ql-editor[contenteditable=\"true\"]');" +
            "    const classNames = Array.from(comment.querySelectorAll('*')).map(e => e.className).filter(c => c && (c.includes('reply') || c.includes('comment'))).slice(0, 10);" +
            "    return { visible: false, reason: 'reply_box_not_found', editorCount: allEditors.length, commentClasses: classNames, commentHTML: comment.innerHTML.substring(0, 800) };" +
            "  }" +
            "  const editor = replyBox.querySelector('div.ql-editor[contenteditable=\"true\"]');" +
            "  if (!editor) {" +
            "    const anyEditor = replyBox.querySelector('[contenteditable=\"true\"]');" +
            "    if (anyEditor) return { visible: true, reason: 'found_contenteditable', editorTag: anyEditor.tagName, editorClass: anyEditor.className };" +
            "    return { visible: false, reason: 'editor_not_found', replyBoxClass: replyBox.className, replyBoxHTML: replyBox.innerHTML.substring(0, 500) };" +
            "  }" +
            "  const isVisible = editor.offsetParent !== null;" +
            "  return { visible: isVisible, reason: isVisible ? 'ok' : 'editor_hidden', editorContent: editor.innerHTML.substring(0, 200), replyBoxClass: replyBox.className };" +
            "})()";

        var resultJson = await context.Page.EvaluateAsync<string>(
            $"JSON.stringify({jsScript})",
            cancellationToken);

        logger.LogInformationEvent("feed-action", "reply_box_visibility_check",
            ("PostIndex", context.PostIndex),
            ("CommentIndex", commentIndex),
            ("ResultLength", resultJson?.Length ?? 0),
            ("Result", resultJson?.Length > 1000 ? resultJson[..1000] + "..." : resultJson ?? "null"));

        if (string.IsNullOrEmpty(resultJson))
            return false;

        try
        {
            var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var result = System.Text.Json.JsonSerializer.Deserialize<ReplyBoxVisibilityResult>(resultJson, options);
            return result?.Visible ?? false;
        }
        catch
        {
            return false;
        }
    }

    private record ReplyBoxVisibilityResult(
        bool Visible,
        string? Reason,
        int? PostCount,
        int? CommentCount,
        string? ReplyBoxHTML,
        string? EditorContent,
        int? EditorCount,
        string[]? CommentClasses,
        string? CommentHTML,
        string? EditorTag,
        string? EditorClass,
        string? ReplyBoxClass);

    private record FillReplyResult(
        bool Success,
        string? Error,
        int? PostCount = null,
        int? CommentCount = null,
        string[]? ReplyRelatedClasses = null,
        string? ReplyBoxInnerHTML = null,
        string? BeforeContent = null,
        string? AfterContent = null,
        bool? ContentChanged = null);

    private record BestCommentResult(int Index, string? Text, string? Author, int ReactionCount, int TotalComments);

    /// <summary>
    /// Counts all ql-editor elements (comment text areas) within the post.
    /// Used to detect when a new reply editor appears.
    /// </summary>
    private async Task<int> CountEditorsInPostAsync(FeedActionContext context, CancellationToken cancellationToken)
    {
        var jsScript = $@"
            (() => {{
                const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
                const post = posts[{context.PostIndex}];
                if (!post) return 0;
                const editors = post.querySelectorAll('div.ql-editor[contenteditable=""true""]');
                return editors.length;
            }})()
        ";

        return await context.Page.EvaluateAsync<int>(jsScript, cancellationToken);
    }

    /// <summary>
    /// Waits for a new editor to appear and returns its index.
    /// Compares current editor count with the count before clicking reply.
    /// </summary>
    private async Task<int> FindNewEditorIndexAsync(FeedActionContext context, int editorCountBefore, CancellationToken cancellationToken)
    {
        // The new reply editor should be the last one that appeared
        var jsScript = $@"
            (() => {{
                const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
                const post = posts[{context.PostIndex}];
                if (!post) return -1;

                const editors = post.querySelectorAll('div.ql-editor[contenteditable=""true""]');
                const currentCount = editors.length;

                // If we have more editors than before, the new one is the reply editor
                if (currentCount > {editorCountBefore}) {{
                    // Find the editor that's inside a reply box (comments-comment-box--reply)
                    for (let i = 0; i < editors.length; i++) {{
                        const editor = editors[i];
                        const replyBox = editor.closest('div.comments-comment-box--reply');
                        if (replyBox) {{
                            return i;
                        }}
                    }}
                    // Fallback: return the last editor
                    return currentCount - 1;
                }}

                return -1;
            }})()
        ";

        return await context.Page.EvaluateAsync<int>(jsScript, cancellationToken);
    }

    /// <summary>
    /// Executes a JavaScript command on a specific editor within the post.
    /// Helper to avoid repeating the editor lookup code.
    /// </summary>
    private async Task<bool> ExecuteOnEditorAsync(
        FeedActionContext context,
        int editorIndex,
        string editorCommand,
        CancellationToken cancellationToken)
    {
        var jsScript = $@"
            (() => {{
                const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
                const post = posts[{context.PostIndex}];
                if (!post) return false;
                const editors = post.querySelectorAll('div.ql-editor[contenteditable=""true""]');
                const editor = editors[{editorIndex}];
                if (!editor) return false;
                editor.focus();
                {editorCommand}
                return true;
            }})()
        ";
        return await context.Page.EvaluateAsync<bool>(jsScript, cancellationToken);
    }

    /// <summary>
    /// Fills a specific editor by its index within the post.
    /// Types character by character with random delays to simulate human behavior.
    /// Preserves any existing @mention that LinkedIn auto-fills.
    /// </summary>
    private async Task<bool> FillEditorByIndexAsync(FeedActionContext context, int editorIndex, string text, CancellationToken cancellationToken)
    {
        // Step 1: Focus the editor and position cursor at the end (after @mention if present)
        var focusScript = $@"
            (() => {{
                const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
                const post = posts[{context.PostIndex}];
                if (!post) return {{ success: false, error: 'Post not found' }};

                const editors = post.querySelectorAll('div.ql-editor[contenteditable=""true""]');
                const editor = editors[{editorIndex}];
                if (!editor) return {{ success: false, error: 'Editor not found', editorCount: editors.length, requestedIndex: {editorIndex} }};

                editor.focus();
                const mentionLink = editor.querySelector('a.ql-mention');
                const hadMention = !!mentionLink;

                // Move cursor to the end
                const selection = window.getSelection();
                const range = document.createRange();
                range.selectNodeContents(editor);
                range.collapse(false);
                selection.removeAllRanges();
                selection.addRange(range);

                // Add space after @mention if needed
                if (mentionLink && !(editor.textContent || '').endsWith(' ')) {{
                    document.execCommand('insertText', false, ' ');
                }}

                return {{ success: true, hadMention: hadMention, editorIndex: {editorIndex} }};
            }})()
        ";

        var focusResultJson = await context.Page.EvaluateAsync<string>(
            $"JSON.stringify({focusScript})",
            cancellationToken);

        if (string.IsNullOrEmpty(focusResultJson))
            return false;

        try
        {
            var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var focusResult = System.Text.Json.JsonSerializer.Deserialize<FillEditorResult>(focusResultJson, options);
            if (focusResult?.Success != true)
                return false;
        }
        catch
        {
            return false;
        }

        // Step 2: Type each character with random delay to simulate human typing
        var random = new Random();
        const int minDelayMs = 30;
        const int maxDelayMs = 100;

        foreach (var c in text)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (c == '\r') continue;

            var command = c == '\n'
                ? "document.execCommand('insertParagraph', false, null);"
                : $"document.execCommand('insertText', false, '{EscapeJsChar(c)}');";

            await ExecuteOnEditorAsync(context, editorIndex, command, cancellationToken);
            await Task.Delay(random.Next(minDelayMs, maxDelayMs), cancellationToken);
        }

        // Step 3: Trigger final input event
        await ExecuteOnEditorAsync(context, editorIndex,
            "editor.dispatchEvent(new Event('input', { bubbles: true })); editor.dispatchEvent(new Event('change', { bubbles: true }));",
            cancellationToken);

        logger.LogInformationEvent("feed-action", "fill_editor_completed",
            ("PostIndex", context.PostIndex),
            ("EditorIndex", editorIndex),
            ("TextLength", text.Length));

        return true;
    }

    private static string EscapeJsChar(char c) => c switch
    {
        '\\' => "\\\\",
        '\'' => "\\'",
        '"' => "\\\"",
        _ => c.ToString()
    };

    /// <summary>
    /// Clicks the submit button near a specific editor (inside the same reply box).
    /// </summary>
    private async Task<bool> ClickSubmitButtonNearEditorAsync(FeedActionContext context, int editorIndex, CancellationToken cancellationToken)
    {
        var jsScript = $@"
            (() => {{
                const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
                const post = posts[{context.PostIndex}];
                if (!post) return false;

                const editors = post.querySelectorAll('div.ql-editor[contenteditable=""true""]');
                const editor = editors[{editorIndex}];
                if (!editor) return false;

                // Find the reply box that contains this editor
                const replyBox = editor.closest('div.comments-comment-box--reply');
                if (!replyBox) {{
                    // Fallback: look for any submit button in the form
                    const form = editor.closest('form');
                    if (form) {{
                        const submitBtn = form.querySelector('button.comments-comment-box__submit-button--cr');
                        if (submitBtn) {{
                            submitBtn.click();
                            return true;
                        }}
                    }}
                    return false;
                }}

                // Find the submit button inside the reply box
                const submitBtn = replyBox.querySelector('button.comments-comment-box__submit-button--cr');
                if (!submitBtn) return false;

                submitBtn.click();
                return true;
            }})()
        ";

        var clicked = await context.Page.EvaluateAsync<bool>(jsScript, cancellationToken);

        logger.LogInformationEvent("feed-action", "submit_near_editor_result",
            ("PostIndex", context.PostIndex),
            ("EditorIndex", editorIndex),
            ("Clicked", clicked));

        return clicked;
    }

    private record FillEditorResult(bool Success, string? Error, int? EditorCount, int? RequestedIndex, bool? HadMention, int? EditorIndex);

    private string GetNextTemplate(LinkedInFeedConfiguration config)
    {
        var templates = config.CommentTemplates;
        if (templates.Count == 0) return "";

        var template = templates[_templateIndex % templates.Count];
        _templateIndex++;
        return template;
    }
}

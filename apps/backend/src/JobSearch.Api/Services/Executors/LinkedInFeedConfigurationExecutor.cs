using JobSearch.Api.Extensions;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;
using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Events;
using JobSearch.Api.Services.Linkedin;
using JobSearch.Api.Services.Linkedin.FeedActions;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Services.Executors;

/// <summary>
/// Executor for LinkedIn Feed navigation and interactions.
/// Processes posts in the feed and performs configured actions (like, comment, share).
/// </summary>
public class LinkedInFeedConfigurationExecutor(
    IBrowserAutomation browser,
    ApplicationDbContext dbContext,
    IFeedProcessingEventService eventService,
    IFeedActionHandler actionHandler,
    ILinkedInFeedAuthorActionRepository authorActionRepository,
    ILinkedInFeedAiService aiService,
    IStructuredLogger<LinkedInFeedConfigurationExecutor> logger) : IConfigurationExecutor
{
    private const string LinkedInFeedUrl = "https://www.linkedin.com/feed/";
    private const int ScrollToPostPauseMs = 200;
    private const int MatchedPostPauseMs = 500;
    private const int BeforeCommentDelayMs = 2000;

    public async Task<ExecutionResult> ExecuteAsync(Process process, CancellationToken cancellationToken)
    {
        var configuration = process.Configuration;

        try
        {
            var feedConfig = await LoadConfigurationAsync(configuration.Id, cancellationToken);
            if (feedConfig == null)
            {
                return new ExecutionResult(false, Error: "LinkedIn Feed configuration not found");
            }

            LogExecutionStart(configuration, feedConfig);

            await PublishProcessStartedAsync(process, configuration);

            // Reset action handler for new session
            actionHandler.Reset();

            await using var page = await browser.NewPageAsync(cancellationToken);

            logger.LogInformationEvent("linkedin-feed", "browser_page_created");

            await NavigateToFeedAsync(page, process, feedConfig, cancellationToken);

            var stats = await ProcessFeedPostsAsync(page, process, feedConfig, cancellationToken);

            var summary = GenerateSummary(stats);

            LogExecutionComplete(stats, feedConfig);

            await PublishProcessCompletedAsync(process, stats, summary);

            return new ExecutionResult(true, Message: summary);
        }
        catch (Exception ex)
        {
            return await HandleExecutionErrorAsync(process, configuration, ex);
        }
    }

    private async Task<LinkedInFeedConfiguration?> LoadConfigurationAsync(Guid configurationId, CancellationToken cancellationToken) =>
        await dbContext.LinkedInFeedConfigurations
            .Include(c => c.ActionFilters)
            .FirstOrDefaultAsync(c => c.ConfigurationId == configurationId, cancellationToken);

    private void LogExecutionStart(ConfigurationEntity configuration, LinkedInFeedConfiguration feedConfig) =>
        logger.LogInformationEvent("linkedin-feed", "starting_execution",
            ("ConfigurationName", configuration.Name),
            ("CustomSearchUrl", feedConfig.CustomSearchUrl ?? "(default feed)"),
            ("LikeEnabled", feedConfig.LikeEnabled),
            ("LikeMode", feedConfig.LikeMode.ToString()),
            ("CommentEnabled", feedConfig.CommentEnabled),
            ("ShareEnabled", feedConfig.ShareEnabled),
            ("MaxLikesPerSession", feedConfig.MaxLikesPerSession),
            ("IncludeKeywords", string.Join(", ", feedConfig.IncludeKeywords)),
            ("ExcludeKeywords", string.Join(", ", feedConfig.ExcludeKeywords)));

    private async Task PublishProcessStartedAsync(Process process, ConfigurationEntity configuration) =>
        await eventService.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.ProcessStarted,
            process.Id,
            Message: $"Starting feed navigation for {configuration.Name}"));

    private async Task NavigateToFeedAsync(BrowserPage page, Process process, LinkedInFeedConfiguration feedConfig, CancellationToken cancellationToken)
    {
        // Use custom search URL if provided, otherwise use default feed
        var targetUrl = !string.IsNullOrWhiteSpace(feedConfig.CustomSearchUrl)
            ? feedConfig.CustomSearchUrl
            : LinkedInFeedUrl;

        var isCustomUrl = !string.IsNullOrWhiteSpace(feedConfig.CustomSearchUrl);

        logger.LogInformationEvent("linkedin-feed", "navigating_to_feed",
            ("Url", targetUrl),
            ("IsCustomUrl", isCustomUrl));

        await page.NavigateAsync(targetUrl, cancellationToken);
        await page.WaitAsync(3000, cancellationToken);

        // Wait for the feed container to be visible before proceeding
        await WaitForFeedContainerAsync(page, cancellationToken);

        var message = isCustomUrl
            ? "Navigated to LinkedIn search results"
            : "Navigated to LinkedIn feed";

        await eventService.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.Scrolling,
            process.Id,
            CurrentScroll: 0,
            Message: message));
    }

    private async Task WaitForFeedContainerAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        const int maxRetries = 5;
        const int retryDelayMs = 1000;

        for (var i = 0; i < maxRetries; i++)
        {
            // Try new selector first, then legacy
            var postCount = await page.CountAsync(LinkedInFeedSelectors.Feed.Post, cancellationToken);

            if (postCount > 0)
            {
                logger.LogInformationEvent("linkedin-feed", "feed_container_found",
                    ("PostCount", postCount),
                    ("Selector", "new"));
                return;
            }

            // Try legacy selector
            postCount = await page.CountAsync(LinkedInFeedSelectors.Feed.PostLegacy, cancellationToken);
            if (postCount > 0)
            {
                logger.LogInformationEvent("linkedin-feed", "feed_container_found",
                    ("PostCount", postCount),
                    ("Selector", "legacy"));
                return;
            }

            logger.LogInformationEvent("linkedin-feed", "waiting_for_feed_container",
                ("Attempt", i + 1),
                ("MaxRetries", maxRetries));

            // Scroll down a bit to trigger lazy loading
            await page.EvaluateAsync("window.scrollBy(0, 300)", cancellationToken);
            await page.WaitAsync(retryDelayMs, cancellationToken);
        }

        logger.LogWarningEvent("linkedin-feed", "feed_container_not_found_after_retries",
            ("MaxRetries", maxRetries));
    }

    /// <summary>
    /// Determines which post selector works for this session (new or legacy).
    /// </summary>
    private async Task<string> DeterminePostSelectorAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        // Try new selector first
        var newSelectorCount = await page.CountAsync(LinkedInFeedSelectors.Feed.Post, cancellationToken);
        if (newSelectorCount > 0)
        {
            logger.LogInformationEvent("linkedin-feed", "using_new_post_selector",
                ("PostCount", newSelectorCount));
            return LinkedInFeedSelectors.Feed.Post;
        }

        // Try legacy selector
        var legacySelectorCount = await page.CountAsync(LinkedInFeedSelectors.Feed.PostLegacy, cancellationToken);
        if (legacySelectorCount > 0)
        {
            logger.LogInformationEvent("linkedin-feed", "using_legacy_post_selector",
                ("PostCount", legacySelectorCount));
            return LinkedInFeedSelectors.Feed.PostLegacy;
        }

        // Default to new selector even if nothing found (will fail gracefully)
        logger.LogWarningEvent("linkedin-feed", "no_posts_found_with_any_selector");
        return LinkedInFeedSelectors.Feed.Post;
    }

    private async Task<FeedProcessingStats> ProcessFeedPostsAsync(
        BrowserPage page,
        Process process,
        LinkedInFeedConfiguration feedConfig,
        CancellationToken cancellationToken)
    {
        var stats = new FeedProcessingStats();

        // Load already processed posts with their action types from database
        var alreadyProcessedPosts = await dbContext.LinkedInProcessedFeedPosts
            .Where(p => p.ConfigurationId == feedConfig.ConfigurationId)
            .Select(p => new { p.PostUrnHash, p.ActionType })
            .ToListAsync(cancellationToken);

        // Group by post hash to track which actions were performed on each post
        var processedPostActions = alreadyProcessedPosts
            .GroupBy(p => p.PostUrnHash)
            .ToDictionary(
                g => g.Key,
                g => g.Select(p => p.ActionType).ToHashSet());

        // Get enabled action types for this configuration
        var enabledActionTypes = GetEnabledActionTypes(feedConfig);

        logger.LogInformationEvent("linkedin-feed", "loaded_processed_posts",
            ("ConfigurationId", feedConfig.ConfigurationId),
            ("AlreadyProcessedCount", alreadyProcessedPosts.Count),
            ("UniquePostsCount", processedPostActions.Count),
            ("EnabledActions", string.Join(", ", enabledActionTypes)));

        var maxPostsToProcess = feedConfig.MaxPostsToProcess;
        var lastProcessedIndex = -1;

        // Determine which selector works for this session
        var postSelector = await DeterminePostSelectorAsync(page, cancellationToken);

        for (var scrollIteration = 0;
             stats.PostsProcessed < maxPostsToProcess;
             scrollIteration++)
        {
            if (actionHandler.AllLimitsReached(feedConfig))
            {
                logger.LogInformationEvent("linkedin-feed", "all_limits_reached");
                break;
            }

            var postCount = await page.CountAsync(postSelector, cancellationToken);

            logger.LogInformationEvent("linkedin-feed", "posts_found_on_scroll",
                ("ScrollIteration", scrollIteration),
                ("PostCount", postCount),
                ("LastProcessedIndex", lastProcessedIndex),
                ("Selector", postSelector));

            if (postCount == 0)
            {
                logger.LogWarningEvent("linkedin-feed", "no_posts_found",
                    ("Selector", postSelector));
                break;
            }

            // If no new posts loaded, we've reached the end
            if (postCount <= lastProcessedIndex + 1)
            {
                logger.LogInformationEvent("linkedin-feed", "no_new_posts_loaded");
                // Scroll to try loading more
                await page.EvaluateAsync("window.scrollBy(0, 500)", cancellationToken);
                await page.WaitAsync(1000, cancellationToken);
                continue;
            }

            lastProcessedIndex = await ProcessPostsSequentiallyAsync(
                page, process, feedConfig, postCount,
                processedPostActions, enabledActionTypes, stats, maxPostsToProcess,
                lastProcessedIndex, postSelector, cancellationToken);
        }

        return stats;
    }

    private async Task<int> ProcessPostsSequentiallyAsync(
        BrowserPage page,
        Process process,
        LinkedInFeedConfiguration feedConfig,
        int postCount,
        Dictionary<string, HashSet<LinkedInFeedActionType>> processedPostActions,
        HashSet<LinkedInFeedActionType> enabledActionTypes,
        FeedProcessingStats stats,
        int maxPostsToProcess,
        int startFromIndex,
        string postSelector,
        CancellationToken cancellationToken)
    {
        // Log cancellation token state at start of processing batch
        if (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarningEvent("linkedin-feed", "cancellation_requested_before_processing",
                ("StartIndex", startFromIndex),
                ("PostCount", postCount));
        }

        var lastProcessedIndex = startFromIndex;

        for (var i = startFromIndex + 1; i < postCount && stats.PostsProcessed < maxPostsToProcess; i++)
        {
            if (actionHandler.AllLimitsReached(feedConfig))
            {
                logger.LogInformationEvent("linkedin-feed", "limits_reached_stopping");
                break;
            }

            // Scroll to this post (human-like: scroll each post into view)
            await ScrollToPostAsync(page, i, postSelector, cancellationToken);
            await page.WaitAsync(ScrollToPostPauseMs, cancellationToken);

            // Click "see more" if present to expand the post (human-like behavior)
            var expandedPost = await TryExpandPostAsync(page, i, postSelector, cancellationToken);
            if (expandedPost)
            {
                await page.WaitAsync(ScrollToPostPauseMs, cancellationToken);
            }

            lastProcessedIndex = i;

            var postUrn = await GetPostUrnAtIndexAsync(page, i, postSelector, cancellationToken);

            // Check if post should be skipped (already processed or previously filtered)
            if (ShouldSkipPost(postUrn, processedPostActions, enabledActionTypes))
            {
                logger.LogInformationEvent("linkedin-feed", "skipping_already_processed_post",
                    ("Index", i),
                    ("PostUrn", postUrn ?? "unknown"));
                continue;
            }

            stats.PostsProcessed++;

            var postText = await GetPostTextAsync(page, i, postSelector, cancellationToken);

            if (string.IsNullOrEmpty(postText))
            {
                logger.LogInformationEvent("linkedin-feed", "post_empty_text",
                    ("Index", i),
                    ("PostUrn", postUrn ?? "unknown"));

                await SaveSkippedPostAsync(
                    postUrn, null, process.Id, feedConfig.ConfigurationId,
                    LinkedInProcessedFeedPostStatus.EmptyText,
                    processedPostActions, cancellationToken);

                stats.PostsSkipped++;
                continue;
            }

            var matchResult = CheckKeywordMatch(postText, feedConfig);

            if (!matchResult.Matches)
            {
                logger.LogInformationEvent("linkedin-feed", "post_skipped",
                    ("Index", i),
                    ("Reason", matchResult.Reason),
                    ("MatchedExcludeKeyword", matchResult.MatchedKeyword ?? "none"));

                await SaveSkippedPostAsync(
                    postUrn, postText, process.Id, feedConfig.ConfigurationId,
                    LinkedInProcessedFeedPostStatus.FilteredByKeywords,
                    processedPostActions, cancellationToken);

                stats.PostsSkipped++;
                continue;
            }

            // Found a matching post - pause longer to simulate human reading
            logger.LogInformationEvent("linkedin-feed", "post_matched",
                ("Index", i),
                ("MatchedIncludeKeyword", matchResult.MatchedKeyword ?? "any"));

            await page.WaitAsync(MatchedPostPauseMs, cancellationToken);

            // Multi-filter AI evaluation (general + per-action filters)
            MultiFilterResult? aiFilterScores = null;
            if (ShouldRunAiFiltering(feedConfig))
            {
                logger.LogInformationEvent("linkedin-feed", "ai_multi_filtering_started",
                    ("Index", i),
                    ("PostUrn", postUrn ?? "unknown"));

                try
                {
                    var filterRequest = BuildMultiFilterRequest(feedConfig);
                    aiFilterScores = await aiService.EvaluatePostMultiFilterAsync(
                        postText,
                        filterRequest,
                        cancellationToken);

                    logger.LogInformationEvent("linkedin-feed", "ai_multi_filtering_result",
                        ("Index", i),
                        ("GeneralScore", aiFilterScores.GeneralScore?.ToString() ?? "null"),
                        ("LikeScore", aiFilterScores.LikeScore?.ToString() ?? "null"),
                        ("CommentScore", aiFilterScores.CommentScore?.ToString() ?? "null"),
                        ("ShareScore", aiFilterScores.ShareScore?.ToString() ?? "null"),
                        ("ShareWithCommentScore", aiFilterScores.ShareWithCommentScore?.ToString() ?? "null"),
                        ("Threshold", feedConfig.AiFilteringThreshold));

                    // Check general filter - if enabled and fails, skip the entire post
                    if (feedConfig.AiFilteringEnabled &&
                        !string.IsNullOrWhiteSpace(feedConfig.AiFilteringInstructions) &&
                        aiFilterScores.GeneralScore.HasValue &&
                        aiFilterScores.GeneralScore.Value < feedConfig.AiFilteringThreshold)
                    {
                        logger.LogInformationEvent("linkedin-feed", "post_filtered_by_ai",
                            ("Index", i),
                            ("GeneralScore", aiFilterScores.GeneralScore.Value),
                            ("Threshold", feedConfig.AiFilteringThreshold));

                        await SaveSkippedPostAsync(
                            postUrn, postText, process.Id, feedConfig.ConfigurationId,
                            LinkedInProcessedFeedPostStatus.FilteredByAi,
                            processedPostActions, cancellationToken);

                        stats.PostsFilteredByAi++;
                        stats.PostsSkipped++;
                        continue;
                    }
                }
                catch (Exception ex)
                {
                    // AI filtering failed - log and continue without filtering
                    logger.LogWarningEvent("linkedin-feed", "ai_multi_filtering_failed",
                        ("Index", i),
                        ("PostUrn", postUrn ?? "unknown"),
                        ("Error", ex.Message));
                    // Continue processing this post without AI filter scores
                }
            }

            stats.PostsMatched++;
            await PublishPostProcessingAsync(process, stats, postText);

            // Extract author info for rate limiting
            var (authorUrn, authorName) = await GetPostAuthorInfoAsync(page, i, postSelector, cancellationToken);

            // Check author rate limit - skip post entirely if author has too many interactions
            if (!string.IsNullOrEmpty(authorUrn) &&
                feedConfig.MaxInteractionsPerAuthor > 0 &&
                !await authorActionRepository.IsInteractionAllowedAsync(
                    authorUrn,
                    feedConfig.ConfigurationId,
                    feedConfig.MaxInteractionsPerAuthor,
                    feedConfig.AuthorInteractionWindowMinutes,
                    cancellationToken))
            {
                var interactionCount = await authorActionRepository.GetInteractionCountInWindowAsync(
                    authorUrn,
                    feedConfig.ConfigurationId,
                    feedConfig.AuthorInteractionWindowMinutes,
                    cancellationToken);

                logger.LogInformationEvent("linkedin-feed", "post_skipped_author_rate_limited",
                    ("Index", i),
                    ("PostUrn", postUrn ?? "unknown"),
                    ("AuthorUrn", authorUrn),
                    ("AuthorName", authorName ?? "unknown"),
                    ("InteractionCount", interactionCount),
                    ("MaxInteractions", feedConfig.MaxInteractionsPerAuthor),
                    ("WindowMinutes", feedConfig.AuthorInteractionWindowMinutes));

                // Skip this post without saving to DB - it can be processed later when the window resets
                stats.PostsSkippedByAuthorRateLimit++;
                continue;
            }

            // Generate AI comment if enabled and instructions are configured
            string? aiGeneratedComment = null;
            if (feedConfig.CommentEnabled && feedConfig.AiCommentEnabled &&
                !string.IsNullOrWhiteSpace(feedConfig.AiCommentInstructions))
            {
                logger.LogInformationEvent("linkedin-feed", "ai_comment_generation_started",
                    ("Index", i),
                    ("PostUrn", postUrn ?? "unknown"));

                try
                {
                    aiGeneratedComment = await aiService.GenerateCommentAsync(
                        postText,
                        feedConfig.AiCommentInstructions,
                        cancellationToken);

                    var commentPreview = aiGeneratedComment?.Length > 80
                        ? aiGeneratedComment[..80] + "..."
                        : aiGeneratedComment ?? "(empty)";

                    logger.LogInformationEvent("linkedin-feed", "ai_comment_generated",
                        ("Index", i),
                        ("CommentLength", aiGeneratedComment?.Length ?? 0),
                        ("CommentPreview", commentPreview));

                    // Wait before commenting to simulate human reading the post and thinking
                    await page.WaitAsync(BeforeCommentDelayMs, cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogErrorEvent(ex, "linkedin-feed", "ai_comment_generation_failed",
                        ("Index", i),
                        ("PostUrn", postUrn ?? "unknown"),
                        ("Error", ex.Message));
                    // Continue without AI comment - will use templates or require approval
                }
            }

            // Extract post metrics (likes and comments count) for filtering
            var (postLikeCount, postCommentCount) = await GetPostMetricsAsync(page, i, postSelector, cancellationToken);

            logger.LogInformationEvent("linkedin-feed", "post_metrics_extracted",
                ("Index", i),
                ("LikeCount", postLikeCount),
                ("CommentCount", postCommentCount));

            var context = new FeedActionContext(
                page, i, postUrn, postText, process.Id, feedConfig,
                AuthorUrn: authorUrn,
                AuthorName: authorName,
                AiGeneratedComment: aiGeneratedComment,
                AiFilterScores: aiFilterScores,
                PostLikeCount: postLikeCount,
                PostCommentCount: postCommentCount);
            var results = await actionHandler.ExecuteActionsAsync(context, cancellationToken);

            UpdateStatsFromResults(stats, results);
            await PublishActionResultsAsync(process, stats, results, context);
        }

        return lastProcessedIndex;
    }

    private async Task ScrollToPostAsync(BrowserPage page, int index, string postSelector, CancellationToken cancellationToken)
    {
        var escapedSelector = EscapeJsString(postSelector);
        var scrollScript = $@"(() => {{
            const posts = document.querySelectorAll('{escapedSelector}');
            if (posts[{index}]) {{
                posts[{index}].scrollIntoView({{ behavior: 'smooth', block: 'center' }});
            }}
        }})()";
        await page.EvaluateAsync(scrollScript, cancellationToken);
    }

    /// <summary>
    /// Escapes a string for safe interpolation into JavaScript single-quoted strings.
    /// </summary>
    private static string EscapeJsString(string value) =>
        value.Replace("\\", "\\\\").Replace("'", "\\'");

    private async Task<string?> GetPostUrnAtIndexAsync(BrowserPage page, int index, string postSelector, CancellationToken cancellationToken)
    {
        var escapedSelector = EscapeJsString(postSelector);
        var script = $@"(() => {{
            const posts = document.querySelectorAll('{escapedSelector}');
            return posts[{index}]?.getAttribute('{LinkedInFeedSelectors.Feed.PostUrnAttribute}') || null;
        }})()";
        return await page.EvaluateAsync<string?>(script, cancellationToken);
    }

    private async Task<bool> TryExpandPostAsync(BrowserPage page, int index, string postSelector, CancellationToken cancellationToken)
    {
        var escapedSelector = EscapeJsString(postSelector);
        var escapedSeeMoreSelector = EscapeJsString(LinkedInFeedSelectors.Feed.SeeMoreButton);
        var script = $@"(() => {{
            const posts = document.querySelectorAll('{escapedSelector}');
            const post = posts[{index}];
            if (!post) return false;
            const seeMoreBtn = post.querySelector('{escapedSeeMoreSelector}');
            if (seeMoreBtn && seeMoreBtn.offsetParent !== null) {{
                seeMoreBtn.click();
                return true;
            }}
            return false;
        }})()";

        var expanded = await page.EvaluateAsync<bool>(script, cancellationToken);

        if (expanded)
        {
            logger.LogInformationEvent("linkedin-feed", "post_expanded",
                ("Index", index));
        }

        return expanded;
    }

    private static HashSet<LinkedInFeedActionType> GetEnabledActionTypes(LinkedInFeedConfiguration config)
    {
        var enabled = new HashSet<LinkedInFeedActionType>();

        if (config.LikeEnabled)
            enabled.Add(LinkedInFeedActionType.Like);
        if (config.CommentEnabled)
            enabled.Add(LinkedInFeedActionType.Comment);
        if (config.ShareEnabled)
            enabled.Add(LinkedInFeedActionType.Repost);
        if (config.ShareWithCommentEnabled)
            enabled.Add(LinkedInFeedActionType.RepostWithComment);

        return enabled;
    }

    private static bool ShouldSkipPost(
        string? postUrn,
        Dictionary<string, HashSet<LinkedInFeedActionType>> processedPostActions,
        HashSet<LinkedInFeedActionType> enabledActionTypes)
    {
        if (string.IsNullOrEmpty(postUrn)) return false;

        var hash = LinkedInProcessedFeedPost.ComputePostUrnHash(postUrn);

        if (!processedPostActions.TryGetValue(hash, out var completedActions))
            return false; // Post not processed at all

        // If post was previously skipped (filtered), skip it again
        if (completedActions.Contains(LinkedInFeedActionType.Skipped))
            return true;

        // If no enabled actions, nothing to do
        if (enabledActionTypes.Count == 0)
            return true;

        // Check if ALL enabled actions have been completed for this post
        return enabledActionTypes.All(action => completedActions.Contains(action));
    }

    private async Task<string?> GetPostTextAsync(BrowserPage page, int index, string postSelector, CancellationToken cancellationToken)
    {
        // Get text specifically from the post content area (div.update-components-text)
        // This avoids including button text, author names, etc.
        var textElements = await page.GetAllTextContentsNthAsync(
            postSelector,
            index,
            LinkedInFeedSelectors.Feed.PostText,
            cancellationToken);

        var text = textElements.Count > 0 ? string.Join(" ", textElements) : null;

        if (!string.IsNullOrEmpty(text))
        {
            // Clean up the text (remove excessive whitespace)
            text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();

            logger.LogInformationEvent("linkedin-feed", "post_text_extracted",
                ("Index", index),
                ("TextLength", text.Length));
        }

        return text;
    }

    private async Task<(string? AuthorUrn, string? AuthorName)> GetPostAuthorInfoAsync(BrowserPage page, int index, string postSelector, CancellationToken cancellationToken)
    {
        // Extract author name
        var authorName = await page.GetTextContentNthAsync(
            postSelector,
            index,
            cancellationToken);

        var escapedSelector = EscapeJsString(postSelector);
        var escapedAuthorLinkSelector = EscapeJsString(LinkedInFeedSelectors.Feed.PostAuthorLink);

        // Try to get from the post itself - look for the author container
        var script = $@"(() => {{
            const posts = document.querySelectorAll('{escapedSelector}');
            const post = posts[{index}];
            if (!post) return null;

            // Try to get author link from the actor container
            const authorLink = post.querySelector('{escapedAuthorLinkSelector}');
            if (authorLink) {{
                const href = authorLink.getAttribute('href');
                if (href) {{
                    // Extract the profile identifier from the URL (e.g., /in/username/)
                    const match = href.match(/\/in\/([^\/\?]+)/);
                    if (match) return match[1];
                }}
            }}

            // Fallback: try data-urn attribute on actor container
            const actor = post.querySelector('.update-components-actor');
            if (actor) {{
                const actorUrn = actor.getAttribute('data-urn');
                if (actorUrn) return actorUrn;
            }}

            return null;
        }})()";

        var authorUrn = await page.EvaluateAsync<string?>(script, cancellationToken);

        // Also get the display name
        var escapedAuthorSelector = EscapeJsString(LinkedInFeedSelectors.Feed.PostAuthor);
        var nameScript = $@"(() => {{
            const posts = document.querySelectorAll('{escapedSelector}');
            const post = posts[{index}];
            if (!post) return null;

            const nameEl = post.querySelector('{escapedAuthorSelector}');
            if (nameEl) {{
                return nameEl.textContent?.trim();
            }}

            return null;
        }})()";

        authorName = await page.EvaluateAsync<string?>(nameScript, cancellationToken);

        if (!string.IsNullOrEmpty(authorUrn))
        {
            logger.LogInformationEvent("linkedin-feed", "author_info_extracted",
                ("Index", index),
                ("AuthorUrn", authorUrn),
                ("AuthorName", authorName ?? "unknown"));
        }

        return (authorUrn, authorName);
    }

    private static KeywordMatchResult CheckKeywordMatch(string postText, LinkedInFeedConfiguration config)
    {
        // Check include keywords - find which one matched
        string? matchedIncludeKeyword = null;
        if (config.IncludeKeywords.Count > 0)
        {
            matchedIncludeKeyword = config.IncludeKeywords
                .FirstOrDefault(k => postText.Contains(k, StringComparison.OrdinalIgnoreCase));

            if (matchedIncludeKeyword == null)
            {
                return new KeywordMatchResult(false, "no_include_keyword_found", null);
            }
        }

        // Check exclude keywords - find which one matched
        if (config.ExcludeKeywords.Count > 0)
        {
            var matchedExcludeKeyword = config.ExcludeKeywords
                .FirstOrDefault(k => postText.Contains(k, StringComparison.OrdinalIgnoreCase));

            if (matchedExcludeKeyword != null)
            {
                return new KeywordMatchResult(false, "exclude_keyword_found", matchedExcludeKeyword);
            }
        }

        return new KeywordMatchResult(true, "matched", matchedIncludeKeyword);
    }

    private async Task PublishPostProcessingAsync(Process process, FeedProcessingStats stats, string postText)
    {
        var postPreview = TruncateText(postText, 80);

        await eventService.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.PostProcessing,
            process.Id,
            Message: $"Post {stats.PostsMatched}: {postPreview}...",
            TotalProcessed: stats.PostsProcessed));
    }

    private static void UpdateStatsFromResults(FeedProcessingStats stats, PostActionResults results)
    {
        stats.LikesCount += results.Results.Count(r => r is { ActionName: "Like", Success: true, RequiresApproval: false });
        stats.CommentsCount += results.Results.Count(r => r is { ActionName: "Comment", Success: true, RequiresApproval: false });
        stats.SharesCount += results.Results.Count(r => r.ActionName is "Repost" or "RepostWithComment" && r is { Success: true, RequiresApproval: false });
        stats.ApprovalsCount += results.Results.Count(r => r.RequiresApproval);
    }

    private async Task PublishActionResultsAsync(
        Process process,
        FeedProcessingStats stats,
        PostActionResults results,
        FeedActionContext context)
    {
        foreach (var result in results.Results.Where(r => r.Success && !r.RequiresApproval))
        {
            var feedPostEvent = CreateFeedPostEvent(context, result.ActionName, LinkedInProcessedFeedPostStatus.Executed);

            await eventService.PublishAsync(new FeedProcessingEvent(
                FeedProcessingEventType.PostExecuted,
                process.Id,
                FeedPost: feedPostEvent,
                Message: result.Message,
                ExecutedCount: stats.LikesCount + stats.SharesCount,
                TotalProcessed: stats.PostsProcessed));
        }

        foreach (var result in results.Results.Where(r => r.RequiresApproval))
        {
            var feedPostEvent = CreateFeedPostEvent(context, result.ActionName, LinkedInProcessedFeedPostStatus.PendingApproval);

            await eventService.PublishAsync(new FeedProcessingEvent(
                FeedProcessingEventType.PostPendingApproval,
                process.Id,
                FeedPost: feedPostEvent,
                PendingApprovalCount: stats.ApprovalsCount,
                TotalProcessed: stats.PostsProcessed,
                Message: result.Message));
        }

        foreach (var result in results.Results.Where(r => !r.Success))
        {
            await eventService.PublishAsync(new FeedProcessingEvent(
                FeedProcessingEventType.PostError,
                process.Id,
                Error: $"{result.ActionName} failed: {result.Error}"));
        }
    }

    private static FeedPostEvent CreateFeedPostEvent(FeedActionContext context, string actionName, LinkedInProcessedFeedPostStatus status)
    {
        var postPreview = TruncateText(context.PostText?.SanitizeForDatabase() ?? "", 100);
        var actionType = actionName switch
        {
            "Like" => LinkedInFeedActionType.Like,
            "Comment" => LinkedInFeedActionType.Comment,
            "Repost" => LinkedInFeedActionType.Repost,
            "RepostWithComment" => LinkedInFeedActionType.RepostWithComment,
            _ => LinkedInFeedActionType.Like
        };

        return new FeedPostEvent(
            Id: Guid.NewGuid(),
            PostUrn: context.PostUrn ?? "",
            PostTextPreview: postPreview,
            ActionType: actionType,
            Status: status,
            ProcessedAt: DateTime.UtcNow);
    }

    private static string GenerateSummary(FeedProcessingStats stats)
    {
        var aiFilteredInfo = stats.PostsFilteredByAi > 0
            ? $" (AI filtered: {stats.PostsFilteredByAi})"
            : "";

        var rateLimitedInfo = stats.PostsSkippedByAuthorRateLimit > 0
            ? $" (rate limited: {stats.PostsSkippedByAuthorRateLimit})"
            : "";

        return $"Feed navigation completed. " +
               $"Posts: {stats.PostsProcessed} processed, {stats.PostsMatched} matched filters, {stats.PostsSkipped} skipped{aiFilteredInfo}{rateLimitedInfo}. " +
               $"Actions: {stats.LikesCount} likes, {stats.CommentsCount} comments, {stats.SharesCount} shares. " +
               $"Pending approval: {stats.ApprovalsCount}.";
    }

    private void LogExecutionComplete(FeedProcessingStats stats, LinkedInFeedConfiguration feedConfig) =>
        logger.LogInformationEvent("linkedin-feed", "execution_completed",
            ("PostsProcessed", stats.PostsProcessed),
            ("PostsMatched", stats.PostsMatched),
            ("PostsSkipped", stats.PostsSkipped),
            ("PostsFilteredByAi", stats.PostsFilteredByAi),
            ("PostsSkippedByAuthorRateLimit", stats.PostsSkippedByAuthorRateLimit),
            ("LikesCount", stats.LikesCount),
            ("CommentsCount", stats.CommentsCount),
            ("SharesCount", stats.SharesCount),
            ("MaxLikesPerSession", feedConfig.MaxLikesPerSession));

    private async Task PublishProcessCompletedAsync(Process process, FeedProcessingStats stats, string summary) =>
        await eventService.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.ProcessCompleted,
            process.Id,
            TotalProcessed: stats.PostsProcessed,
            ExecutedCount: stats.LikesCount + stats.SharesCount,
            SkippedCount: stats.PostsSkipped,
            Message: summary));

    private async Task<ExecutionResult> HandleExecutionErrorAsync(
        Process process,
        ConfigurationEntity configuration,
        Exception ex)
    {
        logger.LogErrorEvent(ex, "linkedin-feed", "execution_error",
            ("ConfigurationName", configuration.Name),
            ("Error", ex.Message));

        await eventService.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.ProcessCompleted,
            process.Id,
            Error: ex.Message));

        return new ExecutionResult(false, Error: ex.Message);
    }

    private static string TruncateText(string text, int maxLength)
    {
        var cleaned = text.Replace("\n", " ").Replace("\r", "");
        return cleaned.Length > maxLength ? cleaned[..maxLength] : cleaned;
    }

    private async Task SaveSkippedPostAsync(
        string? postUrn,
        string? postText,
        Guid processId,
        Guid configurationId,
        LinkedInProcessedFeedPostStatus status,
        Dictionary<string, HashSet<LinkedInFeedActionType>> processedPostActions,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(postUrn)) return;

        var hash = LinkedInProcessedFeedPost.ComputePostUrnHash(postUrn);

        // Track in memory for this session
        if (!processedPostActions.TryGetValue(hash, out var actions))
        {
            actions = [];
            processedPostActions[hash] = actions;
        }
        actions.Add(LinkedInFeedActionType.Skipped);

        // Save to database - sanitize text to remove problematic Unicode characters
        var sanitizedText = postText?.SanitizeForDatabase();
        var postTextPreview = sanitizedText?.Length > 200 ? sanitizedText[..200] : sanitizedText;

        var skippedPost = new LinkedInProcessedFeedPost
        {
            Id = Guid.NewGuid(),
            PostUrn = postUrn,
            PostUrnHash = hash,
            PostTextPreview = postTextPreview,
            ActionType = LinkedInFeedActionType.Skipped,
            Status = status,
            ProcessId = processId,
            ConfigurationId = configurationId,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.LinkedInProcessedFeedPosts.Add(skippedPost);
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformationEvent("linkedin-feed", "skipped_post_saved",
            ("PostUrn", postUrn),
            ("Status", status.ToString()));
    }

    /// <summary>
    /// Determines if any AI filtering should be run based on configuration.
    /// </summary>
    private static bool ShouldRunAiFiltering(LinkedInFeedConfiguration config) =>
        (config.AiFilteringEnabled && !string.IsNullOrWhiteSpace(config.AiFilteringInstructions)) ||
        (config.AiFilteringLikeEnabled && !string.IsNullOrWhiteSpace(config.AiFilteringLikeInstructions)) ||
        (config.AiFilteringCommentEnabled && !string.IsNullOrWhiteSpace(config.AiFilteringCommentInstructions)) ||
        (config.AiFilteringShareEnabled && !string.IsNullOrWhiteSpace(config.AiFilteringShareInstructions)) ||
        (config.AiFilteringShareWithCommentEnabled && !string.IsNullOrWhiteSpace(config.AiFilteringShareWithCommentInstructions));

    /// <summary>
    /// Builds the multi-filter request based on enabled filters and their instructions.
    /// </summary>
    private static MultiFilterRequest BuildMultiFilterRequest(LinkedInFeedConfiguration config) =>
        new(
            config.AiFilteringEnabled ? config.AiFilteringInstructions : null,
            config.AiFilteringLikeEnabled ? config.AiFilteringLikeInstructions : null,
            config.AiFilteringCommentEnabled ? config.AiFilteringCommentInstructions : null,
            config.AiFilteringShareEnabled ? config.AiFilteringShareInstructions : null,
            config.AiFilteringShareWithCommentEnabled ? config.AiFilteringShareWithCommentInstructions : null);

    private record KeywordMatchResult(bool Matches, string Reason, string? MatchedKeyword);

    private async Task<(int LikeCount, int CommentCount)> GetPostMetricsAsync(
        BrowserPage page,
        int index,
        string postSelector,
        CancellationToken cancellationToken)
    {
        var escapedSelector = EscapeJsString(postSelector);

        // Detailed debug script to understand what's happening
        // Returns a simple JSON object that Playwright can deserialize to JsonElement
        var debugScript = $@"(() => {{
            const posts = document.querySelectorAll('{escapedSelector}');
            const post = posts[{index}];

            if (!post) {{
                return {{
                    error: 'post_not_found',
                    totalPosts: posts.length
                }};
            }}

            // Check for social counts container
            const socialCountsDiv = post.querySelector('div.social-details-social-counts');

            // Check for reactions li
            const reactionsLi = post.querySelector('li.social-details-social-counts__reactions');

            // Check for the fallback number span
            const numSpan = post.querySelector('span.social-details-social-counts__social-proof-fallback-number');
            const numSpanInReactions = reactionsLi?.querySelector('span.social-details-social-counts__social-proof-fallback-number');

            // Check for reactions button
            const reactionsBtn = post.querySelector('button[data-reaction-details]');

            // Check for comments li and button
            const commentsLi = post.querySelector('li.social-details-social-counts__comments');
            const commentsBtn = commentsLi?.querySelector('button');
            const commentsBtnDirect = post.querySelector('li.social-details-social-counts__comments button');

            // Get actual values
            const likesText = numSpan?.textContent?.trim() || numSpanInReactions?.textContent?.trim() || '';
            const commentsText = commentsBtn?.textContent?.trim() || commentsBtnDirect?.textContent?.trim() || '';
            const reactionsBtnAriaLabel = reactionsBtn?.getAttribute('aria-label') || '';
            const commentsBtnAriaLabel = commentsBtn?.getAttribute('aria-label') || commentsBtnDirect?.getAttribute('aria-label') || '';

            // Get innerHTML for debugging (first 500 chars)
            const socialAreaHtml = socialCountsDiv?.innerHTML?.substring(0, 500) || 'not_found';

            return {{
                error: null,
                hasSocialCountsDiv: !!socialCountsDiv,
                hasReactionsLi: !!reactionsLi,
                hasNumSpan: !!numSpan,
                hasNumSpanInReactions: !!numSpanInReactions,
                hasReactionsBtn: !!reactionsBtn,
                hasCommentsLi: !!commentsLi,
                hasCommentsBtn: !!commentsBtn,
                likesText: likesText,
                commentsText: commentsText,
                reactionsBtnAriaLabel: (reactionsBtnAriaLabel || '').substring(0, 100),
                commentsBtnAriaLabel: (commentsBtnAriaLabel || '').substring(0, 100),
                socialAreaHtmlPreview: socialAreaHtml
            }};
        }})()";

        try
        {
            // Use JsonElement instead of a custom record - Playwright can deserialize this
            var debugResult = await page.EvaluateAsync<System.Text.Json.JsonElement>(debugScript, cancellationToken);

            // Check for error
            if (debugResult.TryGetProperty("error", out var errorProp) && errorProp.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                var error = errorProp.GetString();
                if (error != null)
                {
                    var totalPosts = debugResult.TryGetProperty("totalPosts", out var tp) ? tp.GetInt32() : 0;
                    logger.LogWarningEvent("linkedin-feed", "post_metrics_debug_error",
                        ("Index", index),
                        ("Error", error),
                        ("TotalPosts", totalPosts));
                    return (0, 0);
                }
            }

            // Extract boolean flags
            var hasSocialCountsDiv = GetBoolProperty(debugResult, "hasSocialCountsDiv");
            var hasReactionsLi = GetBoolProperty(debugResult, "hasReactionsLi");
            var hasNumSpan = GetBoolProperty(debugResult, "hasNumSpan");
            var hasReactionsBtn = GetBoolProperty(debugResult, "hasReactionsBtn");
            var hasCommentsLi = GetBoolProperty(debugResult, "hasCommentsLi");
            var hasCommentsBtn = GetBoolProperty(debugResult, "hasCommentsBtn");

            logger.LogInformationEvent("linkedin-feed", "post_metrics_debug_elements",
                ("Index", index),
                ("HasSocialCountsDiv", hasSocialCountsDiv),
                ("HasReactionsLi", hasReactionsLi),
                ("HasNumSpan", hasNumSpan),
                ("HasReactionsBtn", hasReactionsBtn),
                ("HasCommentsLi", hasCommentsLi),
                ("HasCommentsBtn", hasCommentsBtn));

            // Extract string values
            var likesText = GetStringProperty(debugResult, "likesText");
            var commentsText = GetStringProperty(debugResult, "commentsText");
            var reactionsBtnAriaLabel = GetStringProperty(debugResult, "reactionsBtnAriaLabel");
            var commentsBtnAriaLabel = GetStringProperty(debugResult, "commentsBtnAriaLabel");
            var socialAreaHtml = GetStringProperty(debugResult, "socialAreaHtmlPreview");

            logger.LogInformationEvent("linkedin-feed", "post_metrics_debug_values",
                ("Index", index),
                ("LikesText", likesText),
                ("CommentsText", commentsText),
                ("ReactionsBtnAriaLabel", reactionsBtnAriaLabel),
                ("CommentsBtnAriaLabel", commentsBtnAriaLabel),
                ("SocialAreaHtmlPreview", socialAreaHtml.Length > 200 ? socialAreaHtml[..200] : socialAreaHtml));

            // Now extract the actual values
            int likes = 0;
            int comments = 0;

            // Parse likes from the text
            if (!string.IsNullOrEmpty(likesText))
            {
                var likesMatch = System.Text.RegularExpressions.Regex.Match(likesText, @"(\d+)");
                if (likesMatch.Success)
                {
                    likes = int.Parse(likesMatch.Groups[1].Value);
                }
            }

            // If no likes from span, try from aria-label
            if (likes == 0 && !string.IsNullOrEmpty(reactionsBtnAriaLabel))
            {
                // Try "X others" or "X personas" pattern (e.g., "Miranda Doberti and 19 others")
                var othersMatch = System.Text.RegularExpressions.Regex.Match(reactionsBtnAriaLabel, @"(\d+)\s*(others|otras|personas)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                if (othersMatch.Success)
                {
                    likes = int.Parse(othersMatch.Groups[1].Value) + 1; // +1 for the first person
                }
                else
                {
                    // Try "X reactions" or "X reacciones" pattern (e.g., "5 reactions")
                    var reactionsMatch = System.Text.RegularExpressions.Regex.Match(reactionsBtnAriaLabel, @"(\d+)\s*(reactions?|reacciones?)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (reactionsMatch.Success)
                    {
                        likes = int.Parse(reactionsMatch.Groups[1].Value);
                    }
                    else
                    {
                        // Fallback: just extract any number from the aria-label
                        var numberMatch = System.Text.RegularExpressions.Regex.Match(reactionsBtnAriaLabel, @"(\d+)");
                        if (numberMatch.Success)
                        {
                            likes = int.Parse(numberMatch.Groups[1].Value);
                        }
                    }
                }
            }

            // Parse comments from the text (e.g., "4 comments" or "64 comentarios")
            if (!string.IsNullOrEmpty(commentsText))
            {
                var commentsMatch = System.Text.RegularExpressions.Regex.Match(commentsText, @"(\d+)");
                if (commentsMatch.Success)
                {
                    comments = int.Parse(commentsMatch.Groups[1].Value);
                }
            }

            // If no comments from text, try from aria-label
            if (comments == 0 && !string.IsNullOrEmpty(commentsBtnAriaLabel))
            {
                var ariaMatch = System.Text.RegularExpressions.Regex.Match(commentsBtnAriaLabel, @"(\d+)");
                if (ariaMatch.Success)
                {
                    comments = int.Parse(ariaMatch.Groups[1].Value);
                }
            }

            logger.LogInformationEvent("linkedin-feed", "post_metrics_final_values",
                ("Index", index),
                ("Likes", likes),
                ("Comments", comments));

            return (likes, comments);
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "linkedin-feed", "post_metrics_extraction_failed",
                ("Index", index),
                ("Error", ex.Message),
                ("StackTrace", ex.StackTrace ?? ""));
            return (0, 0);
        }
    }

    private static bool GetBoolProperty(System.Text.Json.JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == System.Text.Json.JsonValueKind.True;

    private static string GetStringProperty(System.Text.Json.JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == System.Text.Json.JsonValueKind.String
            ? prop.GetString() ?? ""
            : "";
}

/// <summary>
/// Statistics for feed processing.
/// </summary>
internal class FeedProcessingStats
{
    public int PostsProcessed { get; set; }
    public int PostsMatched { get; set; }
    public int PostsSkipped { get; set; }
    public int PostsFilteredByAi { get; set; }
    public int PostsSkippedByAuthorRateLimit { get; set; }
    public int LikesCount { get; set; }
    public int CommentsCount { get; set; }
    public int SharesCount { get; set; }
    public int ApprovalsCount { get; set; }
}

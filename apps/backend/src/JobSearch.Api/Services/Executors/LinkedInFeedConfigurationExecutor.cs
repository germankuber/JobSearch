using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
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
    IStructuredLogger<LinkedInFeedConfigurationExecutor> logger) : IConfigurationExecutor
{
    private const string LinkedInFeedUrl = "https://www.linkedin.com/feed/";
    private const int MaxScrollIterations = 50;
    private const int ScrollToPostPauseMs = 200;
    private const int MatchedPostPauseMs = 500;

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

            await NavigateToFeedAsync(page, process, cancellationToken);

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
            .FirstOrDefaultAsync(c => c.ConfigurationId == configurationId, cancellationToken);

    private void LogExecutionStart(ConfigurationEntity configuration, LinkedInFeedConfiguration feedConfig) =>
        logger.LogInformationEvent("linkedin-feed", "starting_execution",
            ("ConfigurationName", configuration.Name),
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

    private async Task NavigateToFeedAsync(BrowserPage page, Process process, CancellationToken cancellationToken)
    {
        logger.LogInformationEvent("linkedin-feed", "navigating_to_feed",
            ("Url", LinkedInFeedUrl));

        await page.NavigateAsync(LinkedInFeedUrl, cancellationToken);
        await page.WaitAsync(3000, cancellationToken);

        await eventService.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.Scrolling,
            process.Id,
            CurrentScroll: 0,
            Message: "Navigated to LinkedIn feed"));
    }

    private async Task<FeedProcessingStats> ProcessFeedPostsAsync(
        BrowserPage page,
        Process process,
        LinkedInFeedConfiguration feedConfig,
        CancellationToken cancellationToken)
    {
        var stats = new FeedProcessingStats();

        // Load already processed post URN hashes from database for this configuration
        var alreadyProcessedHashes = await dbContext.LinkedInProcessedFeedPosts
            .Where(p => p.ConfigurationId == feedConfig.ConfigurationId)
            .Select(p => p.PostUrnHash)
            .ToListAsync(cancellationToken);

        var processedPostHashes = new HashSet<string>(alreadyProcessedHashes);

        logger.LogInformationEvent("linkedin-feed", "loaded_processed_posts",
            ("ConfigurationId", feedConfig.ConfigurationId),
            ("AlreadyProcessedCount", alreadyProcessedHashes.Count));

        var maxPostsToProcess = feedConfig.MaxPostsToProcess;
        var lastProcessedIndex = -1;

        for (var scrollIteration = 0;
             scrollIteration < MaxScrollIterations && stats.PostsProcessed < maxPostsToProcess;
             scrollIteration++)
        {
            if (actionHandler.AllLimitsReached(feedConfig))
            {
                logger.LogInformationEvent("linkedin-feed", "all_limits_reached");
                break;
            }

            var postCount = await page.CountAsync(LinkedInFeedSelectors.Feed.Post, cancellationToken);

            logger.LogInformationEvent("linkedin-feed", "posts_found_on_scroll",
                ("ScrollIteration", scrollIteration),
                ("PostCount", postCount),
                ("LastProcessedIndex", lastProcessedIndex));

            if (postCount == 0)
            {
                logger.LogWarningEvent("linkedin-feed", "no_posts_found");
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
                processedPostHashes, stats, maxPostsToProcess,
                lastProcessedIndex, cancellationToken);
        }

        return stats;
    }

    private async Task<int> ProcessPostsSequentiallyAsync(
        BrowserPage page,
        Process process,
        LinkedInFeedConfiguration feedConfig,
        int postCount,
        HashSet<string> processedPostHashes,
        FeedProcessingStats stats,
        int maxPostsToProcess,
        int startFromIndex,
        CancellationToken cancellationToken)
    {
        var lastProcessedIndex = startFromIndex;

        for (var i = startFromIndex + 1; i < postCount && stats.PostsProcessed < maxPostsToProcess; i++)
        {
            if (actionHandler.AllLimitsReached(feedConfig))
            {
                logger.LogInformationEvent("linkedin-feed", "limits_reached_stopping");
                break;
            }

            // Scroll to this post (human-like: scroll each post into view)
            await ScrollToPostAsync(page, i, cancellationToken);
            await page.WaitAsync(ScrollToPostPauseMs, cancellationToken);

            // Click "see more" if present to expand the post (human-like behavior)
            var expandedPost = await TryExpandPostAsync(page, i, cancellationToken);
            if (expandedPost)
            {
                await page.WaitAsync(ScrollToPostPauseMs, cancellationToken);
            }

            lastProcessedIndex = i;

            var postUrn = await GetPostUrnAtIndexAsync(page, i, cancellationToken);

            if (IsAlreadyProcessed(postUrn, processedPostHashes))
            {
                logger.LogInformationEvent("linkedin-feed", "skipping_already_processed_post",
                    ("Index", i),
                    ("PostUrn", postUrn ?? "unknown"));
                continue;
            }

            TrackProcessedPost(postUrn, processedPostHashes);
            stats.PostsProcessed++;

            var postText = await GetPostTextAsync(page, i, cancellationToken);

            if (string.IsNullOrEmpty(postText))
            {
                logger.LogInformationEvent("linkedin-feed", "post_empty_text",
                    ("Index", i),
                    ("PostUrn", postUrn ?? "unknown"));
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
                stats.PostsSkipped++;
                continue;
            }

            // Found a matching post - pause longer to simulate human reading
            logger.LogInformationEvent("linkedin-feed", "post_matched",
                ("Index", i),
                ("MatchedIncludeKeyword", matchResult.MatchedKeyword ?? "any"));

            await page.WaitAsync(MatchedPostPauseMs, cancellationToken);

            stats.PostsMatched++;
            await PublishPostProcessingAsync(process, stats, postText);

            var context = new FeedActionContext(page, i, postUrn, postText, process.Id, feedConfig);
            var results = await actionHandler.ExecuteActionsAsync(context, cancellationToken);

            UpdateStatsFromResults(stats, results);
            await PublishActionResultsAsync(process, stats, results, context);
        }

        return lastProcessedIndex;
    }

    private async Task ScrollToPostAsync(BrowserPage page, int index, CancellationToken cancellationToken)
    {
        var scrollScript = $@"(() => {{
            const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
            if (posts[{index}]) {{
                posts[{index}].scrollIntoView({{ behavior: 'smooth', block: 'center' }});
            }}
        }})()";
        await page.EvaluateAsync(scrollScript, cancellationToken);
    }

    private async Task<string?> GetPostUrnAtIndexAsync(BrowserPage page, int index, CancellationToken cancellationToken)
    {
        var script = $@"(() => {{
            const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
            return posts[{index}]?.getAttribute('{LinkedInFeedSelectors.Feed.PostUrnAttribute}') || null;
        }})()";
        return await page.EvaluateAsync<string?>(script, cancellationToken);
    }

    private async Task<bool> TryExpandPostAsync(BrowserPage page, int index, CancellationToken cancellationToken)
    {
        var script = $@"(() => {{
            const posts = document.querySelectorAll('{LinkedInFeedSelectors.Feed.Post}');
            const post = posts[{index}];
            if (!post) return false;
            const seeMoreBtn = post.querySelector('{LinkedInFeedSelectors.Feed.SeeMoreButton}');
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

    private static bool IsAlreadyProcessed(string? postUrn, HashSet<string> processedPostHashes)
    {
        if (string.IsNullOrEmpty(postUrn)) return false;
        var hash = LinkedInProcessedFeedPost.ComputePostUrnHash(postUrn);
        return processedPostHashes.Contains(hash);
    }

    private static void TrackProcessedPost(string? postUrn, HashSet<string> processedPostHashes)
    {
        if (!string.IsNullOrEmpty(postUrn))
        {
            var hash = LinkedInProcessedFeedPost.ComputePostUrnHash(postUrn);
            processedPostHashes.Add(hash);
        }
    }

    private async Task<string?> GetPostTextAsync(BrowserPage page, int index, CancellationToken cancellationToken)
    {
        // Get text specifically from the post content area (div.update-components-text)
        // This avoids including button text, author names, etc.
        var textElements = await page.GetAllTextContentsNthAsync(
            LinkedInFeedSelectors.Feed.Post,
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
        var postPreview = TruncateText(context.PostText ?? "", 100);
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

    private static string GenerateSummary(FeedProcessingStats stats) =>
        $"Feed navigation completed. " +
        $"Posts: {stats.PostsProcessed} processed, {stats.PostsMatched} matched filters, {stats.PostsSkipped} skipped. " +
        $"Actions: {stats.LikesCount} likes, {stats.CommentsCount} comments, {stats.SharesCount} shares. " +
        $"Pending approval: {stats.ApprovalsCount}.";

    private void LogExecutionComplete(FeedProcessingStats stats, LinkedInFeedConfiguration feedConfig) =>
        logger.LogInformationEvent("linkedin-feed", "execution_completed",
            ("PostsProcessed", stats.PostsProcessed),
            ("PostsMatched", stats.PostsMatched),
            ("PostsSkipped", stats.PostsSkipped),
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

    private record KeywordMatchResult(bool Matches, string Reason, string? MatchedKeyword);
}

/// <summary>
/// Statistics for feed processing.
/// </summary>
internal class FeedProcessingStats
{
    public int PostsProcessed { get; set; }
    public int PostsMatched { get; set; }
    public int PostsSkipped { get; set; }
    public int LikesCount { get; set; }
    public int CommentsCount { get; set; }
    public int SharesCount { get; set; }
    public int ApprovalsCount { get; set; }
}

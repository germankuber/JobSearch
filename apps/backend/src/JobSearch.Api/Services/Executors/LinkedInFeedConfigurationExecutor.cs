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
    IJobProcessingEventService eventService,
    IFeedActionHandler actionHandler,
    IStructuredLogger<LinkedInFeedConfigurationExecutor> logger) : IConfigurationExecutor
{
    private const string LinkedInFeedUrl = "https://www.linkedin.com/feed/";
    private const int MaxPostsToProcess = 50;
    private const int MaxScrollIterations = 10;
    private const int ScrollPauseMs = 2000;

    public async Task<ExecutionResult> ExecuteAsync(JobApplicationProcess process, CancellationToken cancellationToken)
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

    private async Task PublishProcessStartedAsync(JobApplicationProcess process, ConfigurationEntity configuration) =>
        await eventService.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.ProcessStarted,
            process.Id,
            Message: $"Starting feed navigation for {configuration.Name}"));

    private async Task NavigateToFeedAsync(BrowserPage page, JobApplicationProcess process, CancellationToken cancellationToken)
    {
        logger.LogInformationEvent("linkedin-feed", "navigating_to_feed",
            ("Url", LinkedInFeedUrl));

        await page.NavigateAsync(LinkedInFeedUrl, cancellationToken);
        await page.WaitAsync(3000, cancellationToken);

        await eventService.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.PageChanged,
            process.Id,
            Message: "Navigated to LinkedIn feed"));
    }

    private async Task<FeedProcessingStats> ProcessFeedPostsAsync(
        BrowserPage page,
        JobApplicationProcess process,
        LinkedInFeedConfiguration feedConfig,
        CancellationToken cancellationToken)
    {
        var stats = new FeedProcessingStats();
        var processedPostUrns = new HashSet<string>();

        for (var scrollIteration = 0;
             scrollIteration < MaxScrollIterations && stats.PostsProcessed < MaxPostsToProcess;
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
                ("PostCount", postCount));

            if (postCount == 0)
            {
                logger.LogWarningEvent("linkedin-feed", "no_posts_found");
                break;
            }

            await ProcessVisiblePostsAsync(
                page, process, feedConfig, postCount,
                processedPostUrns, stats, cancellationToken);

            await ScrollForMorePostsAsync(page, process, scrollIteration, stats, cancellationToken);
        }

        return stats;
    }

    private async Task ProcessVisiblePostsAsync(
        BrowserPage page,
        JobApplicationProcess process,
        LinkedInFeedConfiguration feedConfig,
        int postCount,
        HashSet<string> processedPostUrns,
        FeedProcessingStats stats,
        CancellationToken cancellationToken)
    {
        // Get all post URNs at once
        var allPostUrns = await GetAllPostUrnsAsync(page, cancellationToken);

        for (var i = 0; i < postCount && stats.PostsProcessed < MaxPostsToProcess; i++)
        {
            if (actionHandler.AllLimitsReached(feedConfig))
            {
                logger.LogInformationEvent("linkedin-feed", "limits_reached_stopping");
                break;
            }

            var postUrn = i < allPostUrns.Count ? allPostUrns[i] : null;

            if (IsAlreadyProcessed(postUrn, processedPostUrns))
            {
                logger.LogInformationEvent("linkedin-feed", "skipping_already_processed_post",
                    ("Index", i),
                    ("PostUrn", postUrn ?? "unknown"));
                continue;
            }

            TrackProcessedPost(postUrn, processedPostUrns);
            stats.PostsProcessed++;

            var postText = await GetPostTextAsync(page, i, cancellationToken);

            if (string.IsNullOrEmpty(postText))
            {
                stats.PostsSkipped++;
                continue;
            }

            var matchResult = CheckKeywordMatch(postText, feedConfig);

            if (!matchResult.Matches)
            {
                logger.LogInformationEvent("linkedin-feed", matchResult.Reason,
                    ("Index", i));
                stats.PostsSkipped++;
                continue;
            }

            stats.PostsMatched++;
            await PublishPostFoundAsync(process, stats, postText);

            var context = new FeedActionContext(page, i, postUrn, postText, feedConfig);
            var results = await actionHandler.ExecuteActionsAsync(context, cancellationToken);

            UpdateStatsFromResults(stats, results);
            await PublishActionResultsAsync(process, stats, results, context);

            await page.WaitAsync(500, cancellationToken);
        }
    }

    private async Task<List<string>> GetAllPostUrnsAsync(BrowserPage page, CancellationToken cancellationToken) =>
        await page.GetAllAttributeValuesAsync(
            LinkedInFeedSelectors.Feed.Post,
            LinkedInFeedSelectors.Feed.PostUrnAttribute,
            cancellationToken);

    private static bool IsAlreadyProcessed(string? postUrn, HashSet<string> processedPostUrns) =>
        !string.IsNullOrEmpty(postUrn) && processedPostUrns.Contains(postUrn);

    private static void TrackProcessedPost(string? postUrn, HashSet<string> processedPostUrns)
    {
        if (!string.IsNullOrEmpty(postUrn))
        {
            processedPostUrns.Add(postUrn);
        }
    }

    private async Task<string?> GetPostTextAsync(BrowserPage page, int index, CancellationToken cancellationToken)
    {
        // Get all visible text from the Nth post (includes commentary)
        var text = await page.GetInnerTextNthAsync(LinkedInFeedSelectors.Feed.Post, index, cancellationToken);

        if (!string.IsNullOrEmpty(text))
        {
            logger.LogInformationEvent("linkedin-feed", "post_text_extracted",
                ("Index", index),
                ("TextLength", text.Length),
                ("Preview", text.Length > 200 ? text[..200] + "..." : text));
        }

        return text;
    }

    private static KeywordMatchResult CheckKeywordMatch(string postText, LinkedInFeedConfiguration config)
    {
        var matchesInclude = config.IncludeKeywords.Count == 0 ||
            config.IncludeKeywords.Any(k => postText.Contains(k, StringComparison.OrdinalIgnoreCase));

        if (!matchesInclude)
        {
            return new KeywordMatchResult(false, "post_skipped_no_include_match");
        }

        var matchesExclude = config.ExcludeKeywords.Count > 0 &&
            config.ExcludeKeywords.Any(k => postText.Contains(k, StringComparison.OrdinalIgnoreCase));

        if (matchesExclude)
        {
            return new KeywordMatchResult(false, "post_skipped_exclude_match");
        }

        return new KeywordMatchResult(true, "post_matched");
    }

    private async Task PublishPostFoundAsync(JobApplicationProcess process, FeedProcessingStats stats, string postText)
    {
        var postPreview = TruncateText(postText, 80);

        await eventService.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.JobProcessing,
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
        JobApplicationProcess process,
        FeedProcessingStats stats,
        PostActionResults results,
        FeedActionContext context)
    {
        foreach (var result in results.Results.Where(r => r.Success && !r.RequiresApproval))
        {
            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.JobApplied,
                process.Id,
                AppliedJob: CreateFeedPostEvent(context, result.ActionName),
                Message: result.Message,
                AppliedCount: stats.LikesCount + stats.SharesCount,
                TotalProcessed: stats.PostsProcessed));
        }

        foreach (var result in results.Results.Where(r => r.RequiresApproval))
        {
            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.JobNeedsAnswers,
                process.Id,
                AppliedJob: CreateFeedPostEvent(context, result.ActionName),
                NeedsAnswersCount: stats.ApprovalsCount,
                TotalProcessed: stats.PostsProcessed,
                Message: result.Message));
        }

        foreach (var result in results.Results.Where(r => !r.Success))
        {
            await eventService.PublishAsync(new JobProcessingEvent(
                JobProcessingEventType.JobError,
                process.Id,
                Error: $"{result.ActionName} failed: {result.Error}"));
        }
    }

    private static AppliedJobEvent CreateFeedPostEvent(FeedActionContext context, string actionName)
    {
        var postUrl = ConvertUrnToUrl(context.PostUrn);
        var postPreview = TruncateText(context.PostText ?? "", 100);

        return new AppliedJobEvent(
            Id: Guid.NewGuid(),
            Url: postUrl,
            JobTitle: postPreview,
            Company: $"Feed Action: {actionName}",
            Status: "NeedsAnswers",
            AppliedAt: DateTime.UtcNow);
    }

    private static string ConvertUrnToUrl(string? urn)
    {
        if (string.IsNullOrEmpty(urn))
            return "https://www.linkedin.com/feed/";

        // URN format: urn:li:activity:7123456789012345678
        // URL format: https://www.linkedin.com/feed/update/urn:li:activity:7123456789012345678/
        return $"https://www.linkedin.com/feed/update/{urn}/";
    }

    private async Task ScrollForMorePostsAsync(
        BrowserPage page,
        JobApplicationProcess process,
        int scrollIteration,
        FeedProcessingStats stats,
        CancellationToken cancellationToken)
    {
        logger.LogInformationEvent("linkedin-feed", "scrolling_for_more_posts",
            ("ScrollIteration", scrollIteration + 1),
            ("PostsProcessed", stats.PostsProcessed),
            ("PostsMatched", stats.PostsMatched));

        await page.EvaluateAsync("window.scrollBy(0, window.innerHeight)", cancellationToken);
        await page.WaitAsync(ScrollPauseMs, cancellationToken);

        await eventService.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.PageChanged,
            process.Id,
            CurrentPage: scrollIteration + 2,
            TotalProcessed: stats.PostsProcessed,
            AppliedCount: stats.LikesCount,
            SkippedCount: stats.PostsSkipped,
            Message: $"Scrolling... ({stats.PostsProcessed} posts processed, {stats.LikesCount} likes)"));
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

    private async Task PublishProcessCompletedAsync(JobApplicationProcess process, FeedProcessingStats stats, string summary) =>
        await eventService.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.ProcessCompleted,
            process.Id,
            TotalProcessed: stats.PostsProcessed,
            AppliedCount: stats.LikesCount + stats.SharesCount,
            SkippedCount: stats.PostsSkipped,
            Message: summary));

    private async Task<ExecutionResult> HandleExecutionErrorAsync(
        JobApplicationProcess process,
        ConfigurationEntity configuration,
        Exception ex)
    {
        logger.LogErrorEvent(ex, "linkedin-feed", "execution_error",
            ("ConfigurationName", configuration.Name),
            ("Error", ex.Message));

        await eventService.PublishAsync(new JobProcessingEvent(
            JobProcessingEventType.ProcessCompleted,
            process.Id,
            Error: ex.Message));

        return new ExecutionResult(false, Error: ex.Message);
    }

    private static string TruncateText(string text, int maxLength)
    {
        var cleaned = text.Replace("\n", " ").Replace("\r", "");
        return cleaned.Length > maxLength ? cleaned[..maxLength] : cleaned;
    }

    private record KeywordMatchResult(bool Matches, string Reason);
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

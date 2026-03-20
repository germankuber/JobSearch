using JobSearch.Infrastructure.Logging;
using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Events;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Services.Executors;

/// <summary>
/// Executor for approved feed posts. Navigates to each post and performs the action.
/// </summary>
public class ApprovedPostsExecutor(
    IBrowserAutomation browser,
    ApplicationDbContext dbContext,
    IFeedProcessingEventService eventService,
    IStructuredLogger<ApprovedPostsExecutor> logger)
{
    public async Task ExecuteAsync(Guid processId, CancellationToken cancellationToken)
    {
        var process = await dbContext.Processes
            .Include(p => p.Configuration)
            .FirstOrDefaultAsync(p => p.Id == processId, cancellationToken);

        if (process is null)
        {
            logger.LogErrorEvent("approved-executor", "process_not_found",
                ("ProcessId", processId));
            return;
        }

        try
        {
            await ExecuteApprovedPostsAsync(process, cancellationToken);

            process.Status = ProcessStatus.Completed;
            process.FinishedAt = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            logger.LogErrorEvent(ex, "approved-executor", "execution_error",
                ("ProcessId", processId),
                ("Error", ex.Message));

            process.Status = ProcessStatus.Error;
            process.FinishedAt = DateTime.UtcNow;

            await eventService.PublishAsync(new FeedProcessingEvent(
                FeedProcessingEventType.ProcessCompleted,
                processId,
                Error: ex.Message));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task ExecuteApprovedPostsAsync(Process process, CancellationToken cancellationToken)
    {
        var approvedPosts = await dbContext.LinkedInProcessedFeedPosts
            .Where(p => p.ConfigurationId == process.ConfigurationId
                     && p.Status == LinkedInProcessedFeedPostStatus.Approved)
            .ToListAsync(cancellationToken);

        if (approvedPosts.Count == 0)
        {
            logger.LogInformationEvent("approved-executor", "no_approved_posts");
            return;
        }

        logger.LogInformationEvent("approved-executor", "starting_execution",
            ("ApprovedCount", approvedPosts.Count),
            ("ConfigurationId", process.ConfigurationId));

        await eventService.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.ProcessStarted,
            process.Id,
            Message: $"Executing {approvedPosts.Count} approved actions"));

        await using var page = await browser.NewPageAsync(cancellationToken);

        var executedCount = 0;
        var errorCount = 0;

        foreach (var post in approvedPosts)
        {
            try
            {
                await ExecutePostActionAsync(page, post, process, cancellationToken);

                post.Status = LinkedInProcessedFeedPostStatus.Executed;
                executedCount++;

                var feedPostEvent = FeedProcessingEvent.FromProcessedFeedPost(post);

                await eventService.PublishAsync(new FeedProcessingEvent(
                    FeedProcessingEventType.PostExecuted,
                    process.Id,
                    FeedPost: feedPostEvent,
                    Message: $"Executed {post.ActionType} on post",
                    ExecutedCount: executedCount,
                    TotalProcessed: executedCount + errorCount));
            }
            catch (Exception ex)
            {
                logger.LogErrorEvent(ex, "approved-executor", "post_execution_error",
                    ("PostId", post.Id),
                    ("PostUrn", post.PostUrn),
                    ("Error", ex.Message));

                errorCount++;

                var feedPostEvent = FeedProcessingEvent.FromProcessedFeedPost(post);

                await eventService.PublishAsync(new FeedProcessingEvent(
                    FeedProcessingEventType.PostError,
                    process.Id,
                    FeedPost: feedPostEvent,
                    Error: $"Failed to execute {post.ActionType}: {ex.Message}"));
            }

            // Save after each post to persist status changes
            await dbContext.SaveChangesAsync(cancellationToken);

            // Small delay between actions to avoid rate limiting
            await page.WaitAsync(1000, cancellationToken);
        }

        var summary = $"Execution completed. {executedCount} actions executed, {errorCount} errors.";

        logger.LogInformationEvent("approved-executor", "execution_completed",
            ("ExecutedCount", executedCount),
            ("ErrorCount", errorCount));

        await eventService.PublishAsync(new FeedProcessingEvent(
            FeedProcessingEventType.ProcessCompleted,
            process.Id,
            ExecutedCount: executedCount,
            Message: summary));
    }

    private async Task ExecutePostActionAsync(
        BrowserPage page,
        LinkedInProcessedFeedPost post,
        Process process,
        CancellationToken cancellationToken)
    {
        var postUrl = ConvertUrnToUrl(post.PostUrn);

        logger.LogInformationEvent("approved-executor", "navigating_to_post",
            ("PostUrn", post.PostUrn),
            ("ActionType", post.ActionType.ToString()));

        await page.NavigateAsync(postUrl, cancellationToken);
        await page.WaitAsync(2000, cancellationToken);

        switch (post.ActionType)
        {
            case LinkedInFeedActionType.Like:
                await ExecuteLikeAsync(page, cancellationToken);
                break;
            // TODO: Implement other action types
            default:
                logger.LogWarningEvent("approved-executor", "unsupported_action_type",
                    ("ActionType", post.ActionType.ToString()));
                break;
        }
    }

    private async Task ExecuteLikeAsync(BrowserPage page, CancellationToken cancellationToken)
    {
        // Find and click the like button on the post detail page
        var likeButtonSelector = "button[aria-label*='Like']";

        var count = await page.CountAsync(likeButtonSelector, cancellationToken);
        if (count == 0)
        {
            // Try alternative selector for reactions
            likeButtonSelector = "button.reactions-react-button";
            count = await page.CountAsync(likeButtonSelector, cancellationToken);
        }

        if (count > 0)
        {
            await page.ClickAsync(likeButtonSelector, cancellationToken);
            await page.WaitAsync(500, cancellationToken);

            logger.LogInformationEvent("approved-executor", "like_executed");
        }
        else
        {
            throw new InvalidOperationException("Like button not found on page");
        }
    }

    private static string ConvertUrnToUrl(string postUrn) =>
        $"https://www.linkedin.com/feed/update/{postUrn}/";
}

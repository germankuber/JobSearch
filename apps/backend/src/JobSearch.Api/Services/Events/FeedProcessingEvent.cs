using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Events;

public enum FeedProcessingEventType
{
    ProcessStarted,
    PostProcessing,
    PostExecuted,
    PostPendingApproval,
    PostSkipped,
    PostError,
    Scrolling,
    ProcessCompleted
}

public record FeedPostEvent(
    Guid Id,
    string PostUrn,
    string? PostTextPreview,
    LinkedInFeedActionType ActionType,
    LinkedInProcessedFeedPostStatus Status,
    DateTime ProcessedAt);

public record FeedProcessingEvent(
    FeedProcessingEventType Type,
    Guid ProcessId,
    FeedPostEvent? FeedPost = null,
    int? CurrentScroll = null,
    int? TotalProcessed = null,
    int? ExecutedCount = null,
    int? PendingApprovalCount = null,
    int? SkippedCount = null,
    string? Message = null,
    string? Error = null)
{
    public static FeedPostEvent FromProcessedFeedPost(LinkedInProcessedFeedPost post) =>
        new(post.Id, post.PostUrn, post.PostTextPreview, post.ActionType, post.Status, post.CreatedAt);
}

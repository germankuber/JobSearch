using JobSearch.Api.Services.AI;
using JobSearch.Infrastructure.Browser;
using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Result of executing a feed action on a post.
/// </summary>
public record FeedActionResult(
    bool Success,
    string ActionName,
    string? Message = null,
    string? Error = null,
    bool RequiresApproval = false);

/// <summary>
/// Context passed to feed actions containing all necessary information.
/// </summary>
public record FeedActionContext(
    BrowserPage Page,
    int PostIndex,
    string? PostUrn,
    string? PostText,
    Guid ProcessId,
    LinkedInFeedConfiguration Config,
    string? AuthorUrn = null,
    string? AuthorName = null,
    string? AiGeneratedComment = null,
    MultiFilterResult? AiFilterScores = null,
    int PostLikeCount = 0,
    int PostCommentCount = 0);

/// <summary>
/// Interface for feed actions following the Strategy pattern.
/// Each action (Like, Repost, Comment, etc.) implements this interface.
/// </summary>
public interface IFeedAction
{
    /// <summary>
    /// Unique name for this action (used for logging).
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Priority for execution order (lower = first).
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// Determines if this action should execute based on configuration.
    /// </summary>
    bool IsEnabled(LinkedInFeedConfiguration config);

    /// <summary>
    /// Gets the execution mode for this action.
    /// </summary>
    ActionExecutionMode GetMode(LinkedInFeedConfiguration config);

    /// <summary>
    /// Gets the current count of this action type performed in the session.
    /// </summary>
    int GetCurrentCount();

    /// <summary>
    /// Gets the maximum allowed count per session from configuration.
    /// </summary>
    int GetMaxCount(LinkedInFeedConfiguration config);

    /// <summary>
    /// Checks if the session limit for this action has been reached.
    /// </summary>
    bool HasReachedLimit(LinkedInFeedConfiguration config) =>
        GetCurrentCount() >= GetMaxCount(config);

    /// <summary>
    /// Executes the action on a specific post.
    /// </summary>
    Task<FeedActionResult> ExecuteAsync(FeedActionContext context, CancellationToken cancellationToken);

    /// <summary>
    /// Checks if the action has already been performed on this post.
    /// </summary>
    Task<bool> IsAlreadyPerformedAsync(FeedActionContext context, CancellationToken cancellationToken);
}

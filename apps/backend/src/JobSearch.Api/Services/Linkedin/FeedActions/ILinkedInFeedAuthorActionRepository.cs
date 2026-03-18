using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Repository for tracking actions performed on LinkedIn authors for cooldown rules.
/// </summary>
public interface ILinkedInFeedAuthorActionRepository
{
    /// <summary>
    /// Checks if an action on an author is allowed based on cooldown rules.
    /// Returns true if the cooldown period has passed or no previous action exists.
    /// </summary>
    Task<bool> IsActionAllowedAsync(
        string authorUrn,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        int cooldownMinutes,
        CancellationToken cancellationToken);

    /// <summary>
    /// Records that an action was performed on an author's post.
    /// </summary>
    Task RecordActionAsync(
        string authorUrn,
        string? authorName,
        string? postUrn,
        Guid processId,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gets the time since the last action on an author.
    /// Returns null if no previous action exists.
    /// </summary>
    Task<TimeSpan?> GetTimeSinceLastActionAsync(
        string authorUrn,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        CancellationToken cancellationToken);
}

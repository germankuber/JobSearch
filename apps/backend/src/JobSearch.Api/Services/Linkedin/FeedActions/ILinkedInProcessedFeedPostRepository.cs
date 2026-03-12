using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Repository for tracking processed LinkedIn feed posts to avoid duplicate actions.
/// </summary>
public interface ILinkedInProcessedFeedPostRepository
{
    /// <summary>
    /// Checks if a post has already been processed for a specific action.
    /// </summary>
    Task<bool> IsProcessedAsync(string postUrn, Guid configurationId, LinkedInFeedActionType actionType, CancellationToken cancellationToken);

    /// <summary>
    /// Marks a post as processed for a specific action.
    /// </summary>
    Task MarkAsProcessedAsync(
        string postUrn,
        string? postTextPreview,
        Guid processId,
        Guid configurationId,
        LinkedInFeedActionType actionType,
        LinkedInProcessedFeedPostStatus status,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gets all processed post URN hashes for a configuration and action type.
    /// </summary>
    Task<HashSet<string>> GetProcessedHashesAsync(Guid configurationId, LinkedInFeedActionType actionType, CancellationToken cancellationToken);

    /// <summary>
    /// Gets a processed post by its URN hash.
    /// </summary>
    Task<LinkedInProcessedFeedPost?> GetByHashAsync(string postUrnHash, Guid configurationId, LinkedInFeedActionType actionType, CancellationToken cancellationToken);
}

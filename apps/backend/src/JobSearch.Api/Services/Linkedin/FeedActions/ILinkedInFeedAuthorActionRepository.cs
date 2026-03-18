using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Linkedin.FeedActions;

/// <summary>
/// Repository for tracking actions performed on LinkedIn authors for rate limiting.
/// </summary>
public interface ILinkedInFeedAuthorActionRepository
{
    /// <summary>
    /// Checks if an interaction with an author is allowed based on rate limit rules.
    /// Returns true if the number of interactions within the window is below the max.
    /// </summary>
    Task<bool> IsInteractionAllowedAsync(
        string authorUrn,
        Guid configurationId,
        int maxInteractions,
        int windowMinutes,
        CancellationToken cancellationToken);

    /// <summary>
    /// Gets the count of interactions with an author within the time window.
    /// </summary>
    Task<int> GetInteractionCountInWindowAsync(
        string authorUrn,
        Guid configurationId,
        int windowMinutes,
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
}

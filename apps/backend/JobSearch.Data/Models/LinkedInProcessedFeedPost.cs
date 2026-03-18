using System.Security.Cryptography;
using System.Text;

namespace JobSearch.Data.Models;

/// <summary>
/// Tracks LinkedIn feed posts that have been processed to avoid duplicate actions.
/// </summary>
public class LinkedInProcessedFeedPost
{
    public Guid Id { get; set; }

    /// <summary>
    /// LinkedIn post URN (e.g., urn:li:activity:7123456789012345678)
    /// </summary>
    public string PostUrn { get; set; } = string.Empty;

    /// <summary>
    /// SHA256 hash of the PostUrn for fast lookups.
    /// </summary>
    public string PostUrnHash { get; set; } = string.Empty;

    /// <summary>
    /// Preview of the post text (first 200 chars).
    /// </summary>
    public string? PostTextPreview { get; set; }

    /// <summary>
    /// The action that was taken on this post.
    /// </summary>
    public LinkedInFeedActionType ActionType { get; set; }

    /// <summary>
    /// Whether the action was executed or is pending approval.
    /// </summary>
    public LinkedInProcessedFeedPostStatus Status { get; set; }

    /// <summary>
    /// The process that processed this post.
    /// </summary>
    public Guid ProcessId { get; set; }
    public Process Process { get; set; } = null!;

    /// <summary>
    /// The configuration that processed this post.
    /// </summary>
    public Guid ConfigurationId { get; set; }
    public Configuration Configuration { get; set; } = null!;

    /// <summary>
    /// When the post was processed.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public static string ComputePostUrnHash(string postUrn)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(postUrn));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

public enum LinkedInFeedActionType
{
    Like,
    Comment,
    Repost,
    RepostWithComment,
    /// <summary>
    /// Post was evaluated but skipped (filtered by keywords, AI, or empty text).
    /// Used to avoid re-processing the same post.
    /// </summary>
    Skipped
}

public enum LinkedInProcessedFeedPostStatus
{
    Executed,
    PendingApproval,
    Approved,
    Rejected,
    /// <summary>Post had no text content.</summary>
    EmptyText,
    /// <summary>Post didn't match include keywords or matched exclude keywords.</summary>
    FilteredByKeywords,
    /// <summary>Post was filtered by AI (relevance below threshold).</summary>
    FilteredByAi
}

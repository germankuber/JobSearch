namespace JobSearch.Data.Models;

/// <summary>
/// Tracks actions performed on LinkedIn post authors for cooldown rules.
/// Used to avoid performing too many actions on the same author in a short time.
/// </summary>
public class LinkedInFeedAuthorAction
{
    public Guid Id { get; set; }

    /// <summary>
    /// LinkedIn author URN (e.g., urn:li:member:123456789)
    /// </summary>
    public string AuthorUrn { get; set; } = string.Empty;

    /// <summary>
    /// Display name of the author (for UI display purposes).
    /// </summary>
    public string? AuthorName { get; set; }

    /// <summary>
    /// The action that was performed on a post by this author.
    /// </summary>
    public LinkedInFeedActionType ActionType { get; set; }

    /// <summary>
    /// The post URN where the action was performed.
    /// </summary>
    public string? PostUrn { get; set; }

    /// <summary>
    /// The process that performed this action.
    /// </summary>
    public Guid ProcessId { get; set; }
    public Process Process { get; set; } = null!;

    /// <summary>
    /// The configuration that performed this action.
    /// </summary>
    public Guid ConfigurationId { get; set; }
    public Configuration Configuration { get; set; } = null!;

    /// <summary>
    /// When the action was performed.
    /// </summary>
    public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
}

namespace JobSearch.Data.Models;

/// <summary>
/// Type of action this filter applies to.
/// </summary>
public enum ActionFilterType
{
    /// <summary>Applies to all actions (pre-filter). Posts that fail are skipped entirely.</summary>
    General,
    /// <summary>Applies specifically to Like action.</summary>
    Like,
    /// <summary>Applies specifically to Comment action.</summary>
    Comment,
    /// <summary>Applies specifically to Share action.</summary>
    Share,
    /// <summary>Applies specifically to ShareWithComment action.</summary>
    ShareWithComment
}

/// <summary>
/// Type of filter to apply.
/// </summary>
public enum FilterType
{
    /// <summary>AI-based relevance scoring using instructions.</summary>
    AI,
    /// <summary>Minimum number of likes/reactions required on the post.</summary>
    MinLikes,
    /// <summary>Minimum number of comments required on the post.</summary>
    MinComments
}

/// <summary>
/// Represents a filter that can be applied to actions on LinkedIn posts.
/// </summary>
public class ActionFilter
{
    public Guid Id { get; set; }

    /// <summary>
    /// Foreign key to the parent configuration.
    /// </summary>
    public Guid LinkedInFeedConfigurationId { get; set; }

    /// <summary>
    /// The action type this filter applies to (General, Like, Comment, Share, ShareWithComment).
    /// </summary>
    public ActionFilterType ActionType { get; set; }

    /// <summary>
    /// The type of filter (AI, MinLikes, MinComments).
    /// </summary>
    public FilterType FilterType { get; set; }

    /// <summary>
    /// Whether this filter is enabled.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Instructions for the AI filter. Only used when FilterType is AI.
    /// </summary>
    public string? Instructions { get; set; }

    /// <summary>
    /// Threshold value. For AI filters: 0-100 relevance percentage.
    /// </summary>
    public int Threshold { get; set; } = 70;

    /// <summary>
    /// Minimum value required. For MinLikes/MinComments: the minimum count required.
    /// </summary>
    public int? MinValue { get; set; }

    /// <summary>
    /// Navigation property to the parent configuration.
    /// </summary>
    public LinkedInFeedConfiguration LinkedInFeedConfiguration { get; set; } = null!;
}

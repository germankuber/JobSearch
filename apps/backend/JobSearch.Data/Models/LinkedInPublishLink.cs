namespace JobSearch.Data.Models;

/// <summary>
/// A link to be published on LinkedIn as part of a publish configuration.
/// </summary>
public class LinkedInPublishLink
{
    public Guid Id { get; set; }

    /// <summary>
    /// The URL to be shared in the LinkedIn publication.
    /// </summary>
    public string Url { get; set; } = string.Empty;

    /// <summary>
    /// Optional title for the link (for display purposes).
    /// </summary>
    public string? Title { get; set; }

    /// <summary>
    /// Whether this link has already been published.
    /// </summary>
    public bool IsPublished { get; set; }

    /// <summary>
    /// Date and time when this link was published.
    /// </summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>
    /// The URL of the LinkedIn post created for this link.
    /// </summary>
    public string? LinkedInPostUrl { get; set; }

    /// <summary>
    /// The AI-generated content that was published.
    /// Stored for reference after publication.
    /// </summary>
    public string? PublishedContent { get; set; }

    /// <summary>
    /// Date and time when this link was added.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Order in which links should be published. Lower numbers are published first.
    /// </summary>
    public int Order { get; set; }

    /// <summary>
    /// Foreign key to the parent configuration.
    /// </summary>
    public Guid ConfigurationId { get; set; }

    /// <summary>
    /// Navigation property to the parent configuration.
    /// </summary>
    public LinkedInPublishConfiguration Configuration { get; set; } = null!;
}

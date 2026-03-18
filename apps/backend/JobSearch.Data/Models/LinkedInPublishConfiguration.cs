namespace JobSearch.Data.Models;

/// <summary>
/// Configuration for scheduled LinkedIn publishing.
/// Defines when and what to publish based on AI-generated content.
/// </summary>
public class LinkedInPublishConfiguration
{
    public Guid Id { get; set; }

    /// <summary>
    /// Name of the configuration for identification.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Optional comments or notes about this configuration.
    /// </summary>
    public string? Comments { get; set; }

    /// <summary>
    /// Instructions for the AI to generate the publication content.
    /// Example: "Create a professional post about the article, highlighting key insights for developers."
    /// </summary>
    public string Instructions { get; set; } = string.Empty;

    /// <summary>
    /// Time of day when the publication should be made.
    /// </summary>
    public TimeOnly PublishTime { get; set; }

    /// <summary>
    /// Whether this configuration is active and should be processed by the scheduler.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Date and time when this configuration was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Date and time when this configuration was last updated.
    /// </summary>
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// Date of the last publication made by this configuration.
    /// Used to ensure only one publication per day.
    /// </summary>
    public DateOnly? LastPublishDate { get; set; }

    /// <summary>
    /// Navigation property to the links associated with this configuration.
    /// </summary>
    public List<LinkedInPublishLink> Links { get; set; } = [];
}

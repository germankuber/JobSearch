using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class TwitterFeedAuthorAction
{
    [Key]
    public Guid Id { get; set; }

    // Author identification
    [Required]
    public string AuthorId { get; set; } = string.Empty;

    public string? AuthorUsername { get; set; }

    // Action details
    public TwitterFeedActionType ActionType { get; set; }
    public string? TweetId { get; set; }

    // Relationships
    public Guid ProcessId { get; set; }
    public Guid ConfigurationId { get; set; }

    // Metadata
    public DateTime PerformedAt { get; set; } = DateTime.UtcNow;
}

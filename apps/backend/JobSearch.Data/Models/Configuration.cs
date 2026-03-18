using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class Configuration
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Foreign key to Provider
    public Guid ProviderId { get; set; }

    // Navigation properties
    public Provider Provider { get; set; } = null!;
    public LinkedinConfiguration? LinkedinConfiguration { get; set; }
    public LinkedInFeedConfiguration? LinkedInFeedConfiguration { get; set; }
    public RemoteYeahConfiguration? RemoteYeahConfiguration { get; set; }
    public SearchFilter? SearchFilter { get; set; }
    public ICollection<Process> Processes { get; set; } = [];
}

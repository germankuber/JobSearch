using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class JobAlertConfiguration
{
    public Guid Id { get; set; }

    [MaxLength(200)]
    public required string Name { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Keywords to include. Jobs containing these keywords will pass the filter.
    /// </summary>
    public List<string> IncludeKeywords { get; set; } = [];

    /// <summary>
    /// Keywords to exclude. Jobs containing these keywords will be skipped.
    /// </summary>
    public List<string> ExcludeKeywords { get; set; } = [];

    /// <summary>
    /// AI prompt for intelligent filtering and scoring.
    /// </summary>
    public string? AiFilteringPrompt { get; set; }

    /// <summary>
    /// Minimum score percentage (0-100) required to consider a job as matched.
    /// </summary>
    public int ScoreThreshold { get; set; } = 70;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public List<JobAlertConfigurationProvider> ConfigurationProviders { get; set; } = [];
    public List<JobOffer> JobOffers { get; set; } = [];
}

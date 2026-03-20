using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class JobOffer
{
    public Guid Id { get; set; }

    [MaxLength(500)]
    public required string Title { get; set; }

    [MaxLength(2000)]
    public required string Url { get; set; }

    /// <summary>
    /// Hash of the URL for deduplication.
    /// </summary>
    [MaxLength(64)]
    public required string UrlHash { get; set; }

    /// <summary>
    /// Raw content/description of the job offer.
    /// </summary>
    public string? RawContent { get; set; }

    /// <summary>
    /// Source provider name for reference.
    /// </summary>
    [MaxLength(100)]
    public required string Source { get; set; }

    /// <summary>
    /// Current processing status of the job offer.
    /// </summary>
    public JobOfferStatus Status { get; set; } = JobOfferStatus.Pending;

    /// <summary>
    /// AI score percentage (0-100) if processed.
    /// </summary>
    public int? ScorePercentage { get; set; }

    /// <summary>
    /// AI reasoning for the score.
    /// </summary>
    public string? AiReasoning { get; set; }

    public DateTime FetchedAt { get; set; } = DateTime.UtcNow;

    public DateTime? ProcessedAt { get; set; }

    // Foreign key
    public Guid JobAlertConfigurationId { get; set; }
    public JobAlertConfiguration JobAlertConfiguration { get; set; } = null!;

    // Reference to which provider fetched this job
    public Guid JobAlertProviderId { get; set; }
    public JobAlertProvider JobAlertProvider { get; set; } = null!;
}

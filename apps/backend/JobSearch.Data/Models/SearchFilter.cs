namespace JobSearch.Data.Models;

/// <summary>
/// Reusable search filter that can be applied to any configuration type (LinkedIn, Remote, etc.).
/// Contains keywords filtering and optional AI-based filtering.
/// </summary>
public class SearchFilter
{
    public Guid Id { get; set; }

    // Keywords filtering
    /// <summary>
    /// Keywords that must be present in the job posting. If any keyword matches, the job is considered.
    /// Empty list means no include filter is applied.
    /// </summary>
    public List<string> IncludeKeywords { get; set; } = [];

    /// <summary>
    /// Keywords that must NOT be present in the job posting. If any keyword matches, the job is skipped.
    /// </summary>
    public List<string> ExcludeKeywords { get; set; } = [];

    // AI Filtering (optional)
    /// <summary>
    /// Whether AI filtering is enabled for evaluating content.
    /// </summary>
    public bool AiFilteringEnabled { get; set; }

    /// <summary>
    /// Instructions for the AI to evaluate content relevance.
    /// </summary>
    public string? AiFilteringInstructions { get; set; }

    /// <summary>
    /// Minimum AI score (0-100) for content to pass the filter.
    /// Default is 70.
    /// </summary>
    public int AiFilteringThreshold { get; set; } = 70;

    // Foreign key to Configuration (one-to-one)
    public Guid ConfigurationId { get; set; }

    // Navigation property
    public Configuration Configuration { get; set; } = null!;
}

using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class LinkedinConfiguration
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Skill { get; set; }

    [MaxLength(200)]
    public string? Company { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(100)]
    public string? Country { get; set; }

    public bool EasyApply { get; set; }

    /// <summary>
    /// Maximum number of jobs that need answers before stopping the process.
    /// Default is 2.
    /// </summary>
    public int MaxNeedsAnswersBeforeStop { get; set; } = 2;

    // Foreign key to Configuration (one-to-one)
    public Guid ConfigurationId { get; set; }

    // Navigation property
    public Configuration Configuration { get; set; } = null!;
}

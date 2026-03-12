using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class RemoteYeahConfiguration
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(500)]
    public string SearchParams { get; set; } = string.Empty;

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

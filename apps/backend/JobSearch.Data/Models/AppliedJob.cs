using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;

namespace JobSearch.Data.Models;

public enum AppliedJobStatus
{
    Applied,
    Error,
    AlreadyApplied,
    NeedsAnswers,
    NotSupported,
    Cancelled
}

public class AppliedJob
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Url { get; set; } = string.Empty;

    [Required]
    [MaxLength(64)]
    public string UrlHash { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? JobTitle { get; set; }

    [MaxLength(200)]
    public string? Company { get; set; }

    public AppliedJobStatus Status { get; set; } = AppliedJobStatus.Applied;

    [MaxLength(1000)]
    public string? Error { get; set; }

    /// <summary>
    /// The full job description text (HTML stripped). Useful for answering application questions.
    /// </summary>
    public string? JobDescription { get; set; }

    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

    // Foreign key to Process
    public Guid ProcessId { get; set; }

    // Navigation properties
    public Process Process { get; set; } = null!;
    public ICollection<AppliedJobQuestion> AppliedJobQuestions { get; set; } = [];

    public static string ComputeUrlHash(string url)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(url));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}

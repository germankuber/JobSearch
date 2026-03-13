using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class Resume
{
    public Guid Id { get; set; }

    [MaxLength(500)]
    public required string FileName { get; set; }

    [MaxLength(200)]
    public required string BlobName { get; set; }

    [MaxLength(100)]
    public required string ContentType { get; set; }

    public long FileSize { get; set; }

    public string? ExtractedText { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

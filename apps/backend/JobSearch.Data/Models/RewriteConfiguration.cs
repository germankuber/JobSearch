using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class RewriteConfiguration
{
    public Guid Id { get; set; }

    [MaxLength(200)]
    public required string Name { get; set; }

    [MaxLength(1000)]
    public string? Description { get; set; }

    public string? PatternsText { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

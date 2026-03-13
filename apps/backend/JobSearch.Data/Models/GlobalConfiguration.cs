using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class GlobalConfiguration
{
    public Guid Id { get; set; }

    [MaxLength(500)]
    public string? OpenAiApiKey { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}

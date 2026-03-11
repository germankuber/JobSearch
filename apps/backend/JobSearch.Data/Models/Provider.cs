using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class Provider
{
    public Guid Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public List<LinkedinConfiguration> LinkedinConfigurations { get; set; } = [];
}

// Fixed IDs for providers
public static class ProviderIds
{
    public static readonly Guid LinkedIn = new("11111111-1111-1111-1111-111111111111");
}

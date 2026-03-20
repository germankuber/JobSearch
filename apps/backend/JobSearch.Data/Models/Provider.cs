using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class Provider
{
    public Guid Id { get; set; }

    public ProviderType Name { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public List<Configuration> Configurations { get; set; } = [];
}

// Fixed IDs for providers
public static class ProviderIds
{
    public static readonly Guid LinkedIn = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid LinkedInFeed = new("22222222-2222-2222-2222-222222222222");
    public static readonly Guid RemoteYeah = new("33333333-3333-3333-3333-333333333333");
    public static readonly Guid TwitterFeed = new("44444444-4444-4444-4444-444444444444");
}

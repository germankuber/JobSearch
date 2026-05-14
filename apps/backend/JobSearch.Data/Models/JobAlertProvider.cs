using System.ComponentModel.DataAnnotations;

namespace JobSearch.Data.Models;

public class JobAlertProvider
{
    public Guid Id { get; set; }

    public JobAlertProviderType Name { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [MaxLength(1000)]
    public required string Url { get; set; }

    public JobAlertFetchType FetchType { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public List<JobAlertConfigurationProvider> ConfigurationProviders { get; set; } = [];
}

public enum JobAlertFetchType
{
    Rss,
    Scraping,
    Api
}

// Fixed IDs for job alert providers
public static class JobAlertProviderIds
{
    public static readonly Guid RemoteYeahRss = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid CryptoJobsListRss = new("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid WeWorkRemotelyRss = new("cccccccc-cccc-cccc-cccc-cccccccccccc");
    public static readonly Guid RemoteOKApi = new("dddddddd-dddd-dddd-dddd-dddddddddddd");
    public static readonly Guid RemotiveApi = new("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    public static readonly Guid HireWeb3Rss = new("ffffffff-ffff-ffff-ffff-ffffffffffff");
    public static readonly Guid Web3CareerScraping = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid LinkedInGuestApi = new("22222222-2222-2222-2222-222222222222");
}

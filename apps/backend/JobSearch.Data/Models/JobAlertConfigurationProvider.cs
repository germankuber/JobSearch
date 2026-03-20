namespace JobSearch.Data.Models;

/// <summary>
/// Many-to-many relationship between JobAlertConfiguration and JobAlertProvider.
/// </summary>
public class JobAlertConfigurationProvider
{
    public Guid Id { get; set; }

    public Guid JobAlertConfigurationId { get; set; }
    public JobAlertConfiguration JobAlertConfiguration { get; set; } = null!;

    public Guid JobAlertProviderId { get; set; }
    public JobAlertProvider JobAlertProvider { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

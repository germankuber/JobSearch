namespace JobSearch.BackgroundServices.JobAlerts.Providers;

/// <summary>
/// Represents a raw job offer fetched from a provider before processing.
/// </summary>
public record RawJobOffer(
    string Title,
    string Url,
    string? RawContent,
    DateTime? PublishedAt,
    string? Company = null,
    string? Location = null,
    string? Category = null,
    string? Tags = null);

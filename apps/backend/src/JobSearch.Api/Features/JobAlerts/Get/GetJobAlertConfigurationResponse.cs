namespace JobSearch.Api.Features.JobAlerts.Get;

public record GetJobAlertConfigurationResponse(
    Guid Id,
    string Name,
    string? Description,
    List<Guid> ProviderIds,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    string? AiFilteringPrompt,
    int ScoreThreshold,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string? LinkedInSearchUrl,
    string? LinkedInKeywords,
    string? LinkedInLocation);

namespace JobSearch.Api.Features.JobAlerts.Create;

public record CreateJobAlertConfigurationResponse(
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
    string? LinkedInSearchUrl,
    string? LinkedInKeywords,
    string? LinkedInLocation);

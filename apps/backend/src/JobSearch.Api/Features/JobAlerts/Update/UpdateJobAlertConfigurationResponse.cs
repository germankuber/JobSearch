namespace JobSearch.Api.Features.JobAlerts.Update;

public record UpdateJobAlertConfigurationResponse(
    Guid Id,
    string Name,
    string? Description,
    List<Guid> ProviderIds,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    string? AiFilteringPrompt,
    int ScoreThreshold,
    bool IsActive,
    DateTime UpdatedAt,
    string? LinkedInSearchUrl,
    string? LinkedInKeywords,
    string? LinkedInLocation);

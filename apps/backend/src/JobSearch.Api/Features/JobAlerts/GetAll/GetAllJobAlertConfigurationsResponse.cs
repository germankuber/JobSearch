namespace JobSearch.Api.Features.JobAlerts.GetAll;

public record GetAllJobAlertConfigurationsResponse(List<JobAlertConfigurationDto> Configurations);

public record JobAlertConfigurationDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    int ScoreThreshold,
    List<string> ProviderNames,
    int TotalJobOffers,
    int MatchedJobOffers,
    int PendingJobOffers,
    DateTime CreatedAt,
    DateTime UpdatedAt);

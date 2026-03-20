using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.JobAlerts.Create;

public record CreateJobAlertConfigurationCommand(
    string Name,
    string? Description,
    List<Guid> ProviderIds,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    string? AiFilteringPrompt,
    int ScoreThreshold = 70,
    bool IsActive = true) : IRequest<IResult>;

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.Create;

public record CreateJobAlertConfigurationCommand(
    string Name,
    string? Description,
    List<Guid> ProviderIds,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    string? AiFilteringPrompt,
    int ScoreThreshold = 70,
    bool IsActive = true,
    string? LinkedInSearchUrl = null,
    string? LinkedInKeywords = null,
    string? LinkedInLocation = null) : IRequest<IResult>;

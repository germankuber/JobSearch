using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.Update;

public record UpdateJobAlertConfigurationCommand(
    Guid Id,
    string Name,
    string? Description,
    List<Guid> ProviderIds,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    string? AiFilteringPrompt,
    int ScoreThreshold,
    bool IsActive,
    string? LinkedInSearchUrl = null,
    string? LinkedInKeywords = null,
    string? LinkedInLocation = null) : IRequest<IResult>;

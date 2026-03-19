using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.Shared;

public record ActionFilterDto(
    Guid? Id,
    ActionFilterType ActionType,
    FilterType FilterType,
    bool Enabled,
    string? Instructions,
    int Threshold,
    int? MinValue);

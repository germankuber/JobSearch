using JobSearch.Data.Models;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.Shared;

public record TwitterActionFilterDto(
    Guid? Id,
    TwitterActionFilterType ActionType,
    FilterType FilterType,
    bool Enabled,
    string? Instructions,
    int Threshold,
    int? MinValue);

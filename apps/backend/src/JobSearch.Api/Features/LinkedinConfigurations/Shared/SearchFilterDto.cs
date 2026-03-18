namespace JobSearch.Api.Features.LinkedinConfigurations.Shared;

public record SearchFilterDto(
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    bool AiFilteringEnabled,
    string? AiFilteringInstructions,
    int AiFilteringThreshold);

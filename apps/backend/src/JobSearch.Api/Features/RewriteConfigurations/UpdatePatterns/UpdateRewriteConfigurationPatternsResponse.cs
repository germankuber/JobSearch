namespace JobSearch.Api.Features.RewriteConfigurations.UpdatePatterns;

public record UpdateRewriteConfigurationPatternsResponse(
    Guid Id,
    string Name,
    string? Description,
    string PatternsText,
    DateTime UpdatedAt);

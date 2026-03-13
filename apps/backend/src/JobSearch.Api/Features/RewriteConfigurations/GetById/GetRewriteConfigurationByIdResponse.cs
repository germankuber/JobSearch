namespace JobSearch.Api.Features.RewriteConfigurations.GetById;

public record GetRewriteConfigurationByIdResponse(
    Guid Id,
    string Name,
    string? Description,
    string? PatternsText,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

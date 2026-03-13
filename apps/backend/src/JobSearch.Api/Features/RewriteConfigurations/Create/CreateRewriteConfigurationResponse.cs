namespace JobSearch.Api.Features.RewriteConfigurations.Create;

public record CreateRewriteConfigurationResponse(
    Guid Id,
    string Name,
    string? Description,
    DateTime CreatedAt);

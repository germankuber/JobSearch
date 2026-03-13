namespace JobSearch.Api.Features.RewriteConfigurations.GetAll;

public record GetAllRewriteConfigurationsResponse(
    List<RewriteConfigurationListItem> Configurations);

public record RewriteConfigurationListItem(
    Guid Id,
    string Name,
    string? Description,
    bool HasPatterns,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

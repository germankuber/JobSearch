namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Update;

public record UpdateLinkedInPublishConfigurationResponse(
    Guid Id,
    string Name,
    string? Comments,
    string Instructions,
    TimeOnly PublishTime,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

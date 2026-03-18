namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Create;

public record CreateLinkedInPublishConfigurationResponse(
    Guid Id,
    string Name,
    string? Comments,
    string Instructions,
    TimeOnly PublishTime,
    bool IsActive,
    DateTime CreatedAt);

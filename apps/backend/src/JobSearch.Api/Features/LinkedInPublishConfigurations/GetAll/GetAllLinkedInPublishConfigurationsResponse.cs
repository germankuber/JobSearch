namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetAll;

public record GetAllLinkedInPublishConfigurationsResponse(
    List<LinkedInPublishConfigurationListDto> Configurations);

public record LinkedInPublishConfigurationListDto(
    Guid Id,
    string Name,
    string? Comments,
    TimeOnly PublishTime,
    bool IsActive,
    DateTime CreatedAt,
    DateOnly? LastPublishDate,
    int TotalLinksCount,
    int PublishedLinksCount,
    int PendingLinksCount);

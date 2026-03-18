namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetById;

public record GetLinkedInPublishConfigurationResponse(
    Guid Id,
    string Name,
    string? Comments,
    string Instructions,
    TimeOnly PublishTime,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    DateOnly? LastPublishDate,
    List<LinkedInPublishLinkDto> Links);

public record LinkedInPublishLinkDto(
    Guid Id,
    string Url,
    string? Title,
    bool IsPublished,
    DateTime? PublishedAt,
    string? LinkedInPostUrl,
    string? PublishedContent,
    DateTime CreatedAt,
    int Order);

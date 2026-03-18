namespace JobSearch.Api.Features.LinkedInPublishLinks.GetAll;

public record GetAllLinkedInPublishLinksResponse(
    List<LinkedInPublishLinkListDto> Links);

public record LinkedInPublishLinkListDto(
    Guid Id,
    string Url,
    string? Title,
    bool IsPublished,
    DateTime? PublishedAt,
    string? LinkedInPostUrl,
    string? PublishedContent,
    DateTime CreatedAt);

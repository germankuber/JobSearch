namespace JobSearch.Api.Features.LinkedInPublishLinks.PublishNow;

public record PublishNowLinkedInPublishLinkResponse(
    Guid Id,
    string Url,
    string? Title,
    bool IsPublished,
    DateTime? PublishedAt,
    string? PublishedContent,
    string? LinkedInPostUrl);

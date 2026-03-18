namespace JobSearch.Api.Features.LinkedInPublishLinks.Update;

public record UpdateLinkedInPublishLinkResponse(
    Guid Id,
    string Url,
    string? Title,
    bool IsPublished,
    DateTime? PublishedAt,
    string? LinkedInPostUrl,
    DateTime CreatedAt);

namespace JobSearch.Api.Features.LinkedInPublishLinks.Create;

public record CreateLinkedInPublishLinkResponse(
    Guid Id,
    string Url,
    string? Title,
    bool IsPublished,
    DateTime CreatedAt,
    int Order);

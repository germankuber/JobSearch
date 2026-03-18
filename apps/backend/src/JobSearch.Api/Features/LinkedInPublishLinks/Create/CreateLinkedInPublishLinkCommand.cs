using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Create;

public record CreateLinkedInPublishLinkCommand(
    Guid ConfigurationId,
    string Url,
    string? Title) : IRequest<IResult>;

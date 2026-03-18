using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Update;

public record UpdateLinkedInPublishLinkCommand(
    Guid ConfigurationId,
    Guid Id,
    string Url,
    string? Title) : IRequest<IResult>;

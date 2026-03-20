using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Update;

public record UpdateLinkedInPublishLinkCommand(
    Guid ConfigurationId,
    Guid Id,
    string Url,
    string? Title) : IRequest<IResult>;

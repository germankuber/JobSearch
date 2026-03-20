using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Create;

public record CreateLinkedInPublishLinkCommand(
    Guid ConfigurationId,
    string Url,
    string? Title) : IRequest<IResult>;

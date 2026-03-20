using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.PublishNow;

public record PublishNowLinkedInPublishLinkCommand(
    Guid ConfigurationId,
    Guid LinkId) : IRequest<IResult>;

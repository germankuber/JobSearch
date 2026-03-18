using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishLinks.PublishNow;

public record PublishNowLinkedInPublishLinkCommand(
    Guid ConfigurationId,
    Guid LinkId) : IRequest<IResult>;

using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Delete;

public record DeleteLinkedInPublishLinkCommand(Guid ConfigurationId, Guid Id) : IRequest<IResult>;

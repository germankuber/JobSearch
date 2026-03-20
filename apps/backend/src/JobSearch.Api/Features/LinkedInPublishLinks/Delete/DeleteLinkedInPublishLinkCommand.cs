using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.Delete;

public record DeleteLinkedInPublishLinkCommand(Guid ConfigurationId, Guid Id) : IRequest<IResult>;

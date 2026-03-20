using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishLinks.GetAll;

public record GetAllLinkedInPublishLinksQuery(Guid ConfigurationId) : IRequest<IResult>;

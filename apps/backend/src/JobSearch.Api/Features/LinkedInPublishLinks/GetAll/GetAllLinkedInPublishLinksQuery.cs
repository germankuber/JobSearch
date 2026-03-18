using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishLinks.GetAll;

public record GetAllLinkedInPublishLinksQuery(Guid ConfigurationId) : IRequest<IResult>;

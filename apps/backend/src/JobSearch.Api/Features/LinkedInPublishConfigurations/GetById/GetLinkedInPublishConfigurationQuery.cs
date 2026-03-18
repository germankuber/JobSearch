using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetById;

public record GetLinkedInPublishConfigurationQuery(Guid Id) : IRequest<IResult>;

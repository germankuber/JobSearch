using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetById;

public record GetLinkedInPublishConfigurationQuery(Guid Id) : IRequest<IResult>;

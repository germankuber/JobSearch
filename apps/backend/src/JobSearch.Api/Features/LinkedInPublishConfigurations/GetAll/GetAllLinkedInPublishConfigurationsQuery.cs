using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetAll;

public record GetAllLinkedInPublishConfigurationsQuery() : IRequest<IResult>;

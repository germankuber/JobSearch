using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetById;

public record GetLinkedInFeedConfigurationQuery(Guid Id) : IRequest<IResult>;

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetById;

public record GetTwitterFeedConfigurationQuery(Guid Id) : IRequest<IResult>;

using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetById;

public record GetTwitterFeedConfigurationQuery(Guid Id) : IRequest<IResult>;

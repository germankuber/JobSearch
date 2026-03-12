using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetById;

public record GetLinkedInFeedConfigurationQuery(Guid Id) : IRequest<IResult>;

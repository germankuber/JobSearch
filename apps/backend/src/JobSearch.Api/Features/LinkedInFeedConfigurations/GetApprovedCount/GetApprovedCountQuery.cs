using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetApprovedCount;

public record GetApprovedCountQuery(Guid ConfigurationId) : IRequest<IResult>;

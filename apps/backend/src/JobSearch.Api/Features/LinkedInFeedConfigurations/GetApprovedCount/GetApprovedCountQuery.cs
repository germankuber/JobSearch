using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetApprovedCount;

public record GetApprovedCountQuery(Guid ConfigurationId) : IRequest<IResult>;

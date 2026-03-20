using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.ExecuteApproved;

public record ExecuteApprovedCommand(Guid ConfigurationId) : IRequest<IResult>;

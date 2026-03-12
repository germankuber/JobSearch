using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.ExecuteApproved;

public record ExecuteApprovedCommand(Guid ConfigurationId) : IRequest<IResult>;

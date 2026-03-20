using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetProcessedFeedPosts;

public record GetProcessedFeedPostsQuery(
    Guid ConfigurationId,
    int PageNumber = 1,
    int PageSize = 20,
    LinkedInProcessedFeedPostStatus? Status = null,
    Guid? ProcessId = null,
    string? ContentFilter = null) : IRequest<IResult>;

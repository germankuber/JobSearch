using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetProcessedPosts;

public record GetTwitterProcessedPostsQuery(
    Guid ConfigurationId,
    int PageNumber = 1,
    int PageSize = 20,
    TwitterProcessedPostStatus? Status = null,
    Guid? ProcessId = null,
    string? ContentFilter = null) : IRequest<IResult>;

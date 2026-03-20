using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data.Models;

namespace JobSearch.Api.Features.Processes.GetFeedPosts;

public record GetFeedPostsQuery(
    Guid ProcessId,
    int PageNumber = 1,
    int PageSize = 10,
    LinkedInProcessedFeedPostStatus? Status = null,
    string? ContentFilter = null) : IRequest<IResult>;

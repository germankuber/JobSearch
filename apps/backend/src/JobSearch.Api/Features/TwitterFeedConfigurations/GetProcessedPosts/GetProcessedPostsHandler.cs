using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetProcessedPosts;

public class GetTwitterProcessedPostsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetTwitterProcessedPostsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetTwitterProcessedPostsQuery request, CancellationToken cancellationToken)
    {
        var query = dbContext.TwitterProcessedPosts
            .Where(p => p.ConfigurationId == request.ConfigurationId)
            .AsQueryable();

        if (request.Status.HasValue)
            query = query.Where(p => p.Status == request.Status.Value);

        if (request.ProcessId.HasValue)
            query = query.Where(p => p.ProcessId == request.ProcessId.Value);

        if (!string.IsNullOrWhiteSpace(request.ContentFilter))
            query = query.Where(p => p.TweetTextPreview != null &&
                p.TweetTextPreview.Contains(request.ContentFilter));

        query = query.OrderByDescending(p => p.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = request.PageSize > 0 ? (int)Math.Ceiling((double)totalCount / request.PageSize) : 0;

        var posts = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(p => new TwitterProcessedPostDto(
                p.Id,
                p.TweetId,
                p.TweetTextPreview,
                p.ActionType,
                p.Status,
                p.GeneratedContent,
                p.ProcessId,
                p.CreatedAt))
            .ToListAsync(cancellationToken);

        var response = new GetTwitterProcessedPostsResponse(
            posts,
            new TwitterProcessedPostsPaginationInfo(
                request.PageNumber,
                request.PageSize,
                totalCount,
                totalPages));

        return Results.Ok(response);
    }
}

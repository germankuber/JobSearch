using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Processes.GetFeedPosts;

public class GetFeedPostsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetFeedPostsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetFeedPostsQuery request, CancellationToken cancellationToken)
    {
        var process = await dbContext.Processes
            .FirstOrDefaultAsync(p => p.Id == request.ProcessId, cancellationToken);

        if (process is null)
            return Results.NotFound(new { Message = $"Process {request.ProcessId} not found" });

        var query = dbContext.LinkedInProcessedFeedPosts
            .Where(p => p.ProcessId == request.ProcessId);

        // Apply status filter
        if (request.Status.HasValue)
            query = query.Where(p => p.Status == request.Status.Value);

        // Apply content filter
        if (!string.IsNullOrEmpty(request.ContentFilter))
            query = query.Where(p => p.PostTextPreview != null &&
                p.PostTextPreview.Contains(request.ContentFilter));

        // Get total count for pagination
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = request.PageSize > 0
            ? (int)Math.Ceiling((double)totalCount / request.PageSize)
            : 0;

        // Apply pagination and projection
        var feedPosts = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(p => new FeedPostDto(
                p.Id,
                p.PostUrn,
                p.PostTextPreview,
                p.ActionType,
                p.Status,
                p.CreatedAt))
            .ToListAsync(cancellationToken);

        var pagination = new FeedPostsPaginationInfo(
            request.PageNumber,
            request.PageSize,
            totalCount,
            totalPages);

        return Results.Ok(new GetFeedPostsResponse(feedPosts, pagination));
    }
}

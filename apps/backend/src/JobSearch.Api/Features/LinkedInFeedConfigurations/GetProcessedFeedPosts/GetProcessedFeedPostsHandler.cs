using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetProcessedFeedPosts;

public class GetProcessedFeedPostsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetProcessedFeedPostsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetProcessedFeedPostsQuery request, CancellationToken cancellationToken)
    {
        // Verify configuration exists
        var configurationExists = await dbContext.Configurations
            .AnyAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (!configurationExists)
            return Results.NotFound(new { Message = $"Configuration {request.ConfigurationId} not found" });

        var query = dbContext.LinkedInProcessedFeedPosts
            .Where(p => p.ConfigurationId == request.ConfigurationId);

        // Apply process filter
        if (request.ProcessId.HasValue)
            query = query.Where(p => p.ProcessId == request.ProcessId.Value);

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
        var posts = await query
            .OrderByDescending(p => p.CreatedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(p => new ProcessedFeedPostDto(
                p.Id,
                p.PostUrn,
                p.PostTextPreview,
                p.ActionType,
                p.Status,
                p.ProcessId,
                p.CreatedAt))
            .ToListAsync(cancellationToken);

        var pagination = new ProcessedFeedPostsPaginationInfo(
            request.PageNumber,
            request.PageSize,
            totalCount,
            totalPages);

        return Results.Ok(new GetProcessedFeedPostsResponse(posts, pagination));
    }
}

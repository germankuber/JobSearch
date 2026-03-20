using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetAuthorActions;

public class GetAuthorActionsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAuthorActionsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAuthorActionsQuery request, CancellationToken cancellationToken)
    {
        var query = dbContext.LinkedInFeedAuthorActions
            .Include(a => a.Configuration)
            .AsQueryable();

        if (request.ConfigurationId.HasValue)
        {
            query = query.Where(a => a.ConfigurationId == request.ConfigurationId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = request.PageSize > 0 ? (int)Math.Ceiling((double)totalCount / request.PageSize) : 0;

        // Get paginated actions ordered by most recent
        var actions = await query
            .OrderByDescending(a => a.PerformedAt)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(a => new AuthorActionDto(
                a.Id,
                a.AuthorUrn,
                a.AuthorName,
                a.ActionType,
                a.PostUrn,
                a.Configuration.Name,
                a.ConfigurationId,
                a.PerformedAt))
            .ToListAsync(cancellationToken);

        // Get author summaries (grouped by author)
        var authorSummaries = await query
            .GroupBy(a => new { a.AuthorUrn, a.AuthorName })
            .Select(g => new
            {
                g.Key.AuthorUrn,
                g.Key.AuthorName,
                TotalInteractions = g.Count(),
                LikeCount = g.Count(a => a.ActionType == LinkedInFeedActionType.Like),
                CommentCount = g.Count(a => a.ActionType == LinkedInFeedActionType.Comment),
                ShareCount = g.Count(a => a.ActionType == LinkedInFeedActionType.Repost || a.ActionType == LinkedInFeedActionType.RepostWithComment),
                LastInteractionAt = g.Max(a => a.PerformedAt)
            })
            .OrderByDescending(a => a.LastInteractionAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        // Get recent actions for each author summary
        var authorUrns = authorSummaries.Select(a => a.AuthorUrn).ToList();
        var recentActionsByAuthor = await query
            .Where(a => authorUrns.Contains(a.AuthorUrn))
            .OrderByDescending(a => a.PerformedAt)
            .Select(a => new AuthorActionDto(
                a.Id,
                a.AuthorUrn,
                a.AuthorName,
                a.ActionType,
                a.PostUrn,
                a.Configuration.Name,
                a.ConfigurationId,
                a.PerformedAt))
            .ToListAsync(cancellationToken);

        var summaries = authorSummaries.Select(a => new AuthorSummaryDto(
            a.AuthorUrn,
            a.AuthorName,
            a.TotalInteractions,
            a.LikeCount,
            a.CommentCount,
            a.ShareCount,
            a.LastInteractionAt,
            recentActionsByAuthor
                .Where(r => r.AuthorUrn == a.AuthorUrn)
                .Take(5)
                .ToList()
        )).ToList();

        var response = new GetAuthorActionsResponse(
            actions,
            summaries,
            totalCount,
            request.Page,
            request.PageSize,
            totalPages);

        return Results.Ok(response);
    }
}

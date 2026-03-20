using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.TwitterFeedConfigurations.GetAuthorActions;

public class GetAuthorActionsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetTwitterAuthorActionsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetTwitterAuthorActionsQuery request, CancellationToken cancellationToken)
    {
        var query = dbContext.TwitterFeedAuthorActions
            .Where(a => a.ConfigurationId == request.ConfigurationId)
            .OrderByDescending(a => a.PerformedAt);

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = request.PageSize > 0 ? (int)Math.Ceiling((double)totalCount / request.PageSize) : 0;

        var actions = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(a => new TwitterAuthorActionDto(
                a.Id,
                a.AuthorId,
                a.AuthorUsername,
                a.ActionType,
                a.TweetId,
                a.PerformedAt))
            .ToListAsync(cancellationToken);

        var response = new GetTwitterAuthorActionsResponse(
            actions,
            new AuthorActionsPaginationInfo(
                request.PageNumber,
                request.PageSize,
                totalCount,
                totalPages));

        return Results.Ok(response);
    }
}

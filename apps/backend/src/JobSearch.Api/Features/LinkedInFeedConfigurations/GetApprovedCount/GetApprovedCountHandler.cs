using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetApprovedCount;

public class GetApprovedCountHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetApprovedCountQuery, IResult>
{
    public async Task<IResult> OnHandle(GetApprovedCountQuery request, CancellationToken cancellationToken)
    {
        var count = await dbContext.LinkedInProcessedFeedPosts
            .CountAsync(p => p.ConfigurationId == request.ConfigurationId
                          && p.Status == LinkedInProcessedFeedPostStatus.Approved,
                      cancellationToken);

        return Results.Ok(new GetApprovedCountResponse(count));
    }
}

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.RewriteConfigurations.GetAll;

public class GetAllRewriteConfigurationsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAllRewriteConfigurationsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAllRewriteConfigurationsQuery request, CancellationToken cancellationToken)
    {
        var configurations = await dbContext.RewriteConfigurations
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new RewriteConfigurationListItem(
                c.Id,
                c.Name,
                c.Description,
                !string.IsNullOrEmpty(c.PatternsText),
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(new GetAllRewriteConfigurationsResponse(configurations));
    }
}

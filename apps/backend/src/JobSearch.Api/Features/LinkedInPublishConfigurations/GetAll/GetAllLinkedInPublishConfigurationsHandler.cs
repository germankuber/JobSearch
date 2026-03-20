using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetAll;

public class GetAllLinkedInPublishConfigurationsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAllLinkedInPublishConfigurationsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAllLinkedInPublishConfigurationsQuery request, CancellationToken cancellationToken)
    {
        var configurations = await dbContext.LinkedInPublishConfigurations
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new LinkedInPublishConfigurationListDto(
                c.Id,
                c.Name,
                c.Comments,
                c.PublishTime,
                c.IsActive,
                c.CreatedAt,
                c.LastPublishDate,
                c.Links.Count,
                c.Links.Count(l => l.IsPublished),
                c.Links.Count(l => !l.IsPublished)))
            .ToListAsync(cancellationToken);

        return Results.Ok(new GetAllLinkedInPublishConfigurationsResponse(configurations));
    }
}

using JobSearch.Api.Interfaces;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.JobAlerts.GetAll;

public class GetAllJobAlertConfigurationsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAllJobAlertConfigurationsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAllJobAlertConfigurationsQuery request, CancellationToken cancellationToken)
    {
        var configurations = await dbContext.JobAlertConfigurations
            .Include(c => c.ConfigurationProviders)
                .ThenInclude(cp => cp.JobAlertProvider)
            .Include(c => c.JobOffers)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new JobAlertConfigurationDto(
                c.Id,
                c.Name,
                c.Description,
                c.IsActive,
                c.IncludeKeywords,
                c.ExcludeKeywords,
                c.ScoreThreshold,
                c.ConfigurationProviders.Select(cp => cp.JobAlertProvider.Name.ToString()).ToList(),
                c.JobOffers.Count,
                c.JobOffers.Count(j => j.Status == JobOfferStatus.Matched),
                c.JobOffers.Count(j => j.Status == JobOfferStatus.Pending),
                c.CreatedAt,
                c.UpdatedAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(new GetAllJobAlertConfigurationsResponse(configurations));
    }
}

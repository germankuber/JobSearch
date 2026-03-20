using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.JobAlerts.GetAllProviders;

public class GetAllJobAlertProvidersHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAllJobAlertProvidersQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAllJobAlertProvidersQuery request, CancellationToken cancellationToken)
    {
        var providers = await dbContext.JobAlertProviders
            .Select(p => new JobAlertProviderDto(
                p.Id,
                p.Name.ToString(),
                p.Description,
                p.Url,
                p.FetchType.ToString()))
            .ToListAsync(cancellationToken);

        return Results.Ok(new GetAllJobAlertProvidersResponse(providers));
    }
}

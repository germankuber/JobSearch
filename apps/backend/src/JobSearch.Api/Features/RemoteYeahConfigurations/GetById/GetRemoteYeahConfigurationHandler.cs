using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.GetById;

public class GetRemoteYeahConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetRemoteYeahConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetRemoteYeahConfigurationQuery request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.RemoteYeahConfiguration)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration?.RemoteYeahConfiguration == null)
        {
            return Results.NotFound();
        }

        var remoteYeahConfig = configuration.RemoteYeahConfiguration;

        var response = new GetRemoteYeahConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            remoteYeahConfig.SearchParams,
            remoteYeahConfig.MaxNeedsAnswersBeforeStop,
            configuration.CreatedAt);

        return Results.Ok(response);
    }
}

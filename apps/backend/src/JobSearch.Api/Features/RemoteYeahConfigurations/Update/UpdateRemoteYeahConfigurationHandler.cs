using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.Update;

public class UpdateRemoteYeahConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateRemoteYeahConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateRemoteYeahConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.RemoteYeahConfiguration)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration?.RemoteYeahConfiguration == null)
        {
            return Results.NotFound();
        }

        // Update base configuration
        configuration.Name = request.Name;
        configuration.Description = request.Description;

        // Update RemoteYeah-specific configuration
        var remoteYeahConfig = configuration.RemoteYeahConfiguration;
        remoteYeahConfig.SearchParams = request.SearchParams;
        remoteYeahConfig.MaxNeedsAnswersBeforeStop = request.MaxNeedsAnswersBeforeStop;

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new UpdateRemoteYeahConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            remoteYeahConfig.SearchParams,
            remoteYeahConfig.MaxNeedsAnswersBeforeStop,
            configuration.CreatedAt);

        return Results.Ok(response);
    }
}

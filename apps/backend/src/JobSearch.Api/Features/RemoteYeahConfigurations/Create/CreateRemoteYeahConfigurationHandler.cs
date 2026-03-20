using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Features.RemoteYeahConfigurations.Create;

public class CreateRemoteYeahConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateRemoteYeahConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateRemoteYeahConfigurationCommand request, CancellationToken cancellationToken)
    {
        // Create the base Configuration
        var configuration = new ConfigurationEntity
        {
            Id = Guid.NewGuid(),
            ProviderId = ProviderIds.RemoteYeah,
            Name = request.Name,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow
        };

        // Create the RemoteYeah-specific configuration
        var remoteYeahConfiguration = new RemoteYeahConfiguration
        {
            Id = Guid.NewGuid(),
            ConfigurationId = configuration.Id,
            SearchParams = request.SearchParams,
            MaxNeedsAnswersBeforeStop = request.MaxNeedsAnswersBeforeStop
        };

        dbContext.Configurations.Add(configuration);
        dbContext.RemoteYeahConfigurations.Add(remoteYeahConfiguration);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateRemoteYeahConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            remoteYeahConfiguration.SearchParams,
            remoteYeahConfiguration.MaxNeedsAnswersBeforeStop,
            configuration.CreatedAt);

        return Results.Created($"/api/remoteyeah-configurations/{configuration.Id}", response);
    }
}

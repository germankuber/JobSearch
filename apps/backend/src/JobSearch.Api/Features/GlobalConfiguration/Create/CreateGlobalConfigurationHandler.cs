using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;
using GlobalConfigurationEntity = JobSearch.Data.Models.GlobalConfiguration;

namespace JobSearch.Api.Features.GlobalConfiguration.Create;

public class CreateGlobalConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateGlobalConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateGlobalConfigurationCommand request, CancellationToken cancellationToken)
    {
        // Check if global configuration already exists
        var exists = await dbContext.GlobalConfigurations.AnyAsync(cancellationToken);
        if (exists)
            return Results.Conflict("Global configuration already exists. Use PUT to update.");

        var config = new GlobalConfigurationEntity
        {
            Id = Guid.NewGuid(),
            OpenAiApiKey = request.OpenAiApiKey,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.GlobalConfigurations.Add(config);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateGlobalConfigurationResponse(
            config.Id,
            config.OpenAiApiKey,
            config.CreatedAt);

        return Results.Created("/api/global-configuration", response);
    }
}

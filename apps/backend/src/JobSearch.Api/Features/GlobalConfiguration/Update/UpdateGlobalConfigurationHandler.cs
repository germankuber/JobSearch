using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.GlobalConfiguration.Update;

public class UpdateGlobalConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateGlobalConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateGlobalConfigurationCommand request, CancellationToken cancellationToken)
    {
        var config = await dbContext.GlobalConfigurations
            .FirstOrDefaultAsync(cancellationToken);

        if (config == null)
            return Results.NotFound("Global configuration not found. Use POST to create.");

        config.OpenAiApiKey = request.OpenAiApiKey;
        config.UpdatedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new UpdateGlobalConfigurationResponse(
            config.Id,
            config.OpenAiApiKey,
            config.CreatedAt,
            config.UpdatedAt);

        return Results.Ok(response);
    }
}

using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Executors;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Configurations.Execute;

public class ExecuteConfigurationHandler(
    ApplicationDbContext dbContext,
    IConfigurationExecutorFactory executorFactory)
    : IRequestHandler<ExecuteConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(ExecuteConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.Provider)
            .Include(c => c.LinkedinConfiguration)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration == null)
        {
            return Results.NotFound(new ExecuteConfigurationResponse(
                false,
                null,
                "Configuration not found"));
        }

        var executor = executorFactory.GetExecutor(configuration);
        if (executor == null)
        {
            return Results.BadRequest(new ExecuteConfigurationResponse(
                false,
                null,
                $"No executor found for provider '{configuration.Provider.Name}'"));
        }

        var result = await executor.ExecuteAsync(configuration, cancellationToken);

        return Results.Ok(new ExecuteConfigurationResponse(
            result.Success,
            result.Message,
            result.Error));
    }
}

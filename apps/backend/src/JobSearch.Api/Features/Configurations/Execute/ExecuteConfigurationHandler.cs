using Hangfire;
using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Jobs;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Configurations.Execute;

public class ExecuteConfigurationHandler(
    ApplicationDbContext dbContext,
    IBackgroundJobClient backgroundJobClient)
    : IRequestHandler<ExecuteConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(ExecuteConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.Provider)
            .Include(c => c.LinkedinConfiguration)
            .Include(c => c.LinkedInFeedConfiguration)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration == null)
        {
            return Results.NotFound(new ExecuteConfigurationResponse(
                false,
                null,
                null,
                "Configuration not found"));
        }

        // Create a new JobApplicationProcess
        var process = new JobApplicationProcess
        {
            ConfigurationId = configuration.Id,
            Status = JobApplicationProcessStatus.Running
        };
        dbContext.JobApplicationProcesses.Add(process);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Enqueue the background job
        backgroundJobClient.Enqueue<IJobApplicationBackgroundService>(
            service => service.ExecuteAsync(process.Id, CancellationToken.None));

        return Results.Ok(new ExecuteConfigurationResponse(
            true,
            process.Id,
            $"Job application process started with ID: {process.Id}",
            null));
    }
}

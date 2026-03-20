using Hangfire;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.Executors;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.ExecuteApproved;

public class ExecuteApprovedHandler(
    ApplicationDbContext dbContext,
    IBackgroundJobClient backgroundJobClient)
    : IRequestHandler<ExecuteApprovedCommand, IResult>
{
    public async Task<IResult> OnHandle(ExecuteApprovedCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .Include(c => c.Provider)
            .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (configuration is null)
            return Results.NotFound(new { Message = "Configuration not found" });

        if (configuration.Provider?.Name != ProviderType.LinkedInFeed)
            return Results.BadRequest(new { Message = "Configuration is not a LinkedIn Feed configuration" });

        // Check if there are approved posts
        var approvedCount = await dbContext.LinkedInProcessedFeedPosts
            .CountAsync(p => p.ConfigurationId == request.ConfigurationId
                          && p.Status == LinkedInProcessedFeedPostStatus.Approved,
                      cancellationToken);

        if (approvedCount == 0)
            return Results.BadRequest(new { Message = "No approved posts to execute" });

        // Create a new process for execution
        var process = new Process
        {
            Id = Guid.CreateVersion7(),
            ConfigurationId = configuration.Id,
            StartedAt = DateTime.UtcNow,
            Status = ProcessStatus.Running
        };

        dbContext.Processes.Add(process);
        await dbContext.SaveChangesAsync(cancellationToken);

        // Queue the execution job
        backgroundJobClient.Enqueue<ApprovedPostsExecutor>(
            executor => executor.ExecuteAsync(process.Id, CancellationToken.None));

        return Results.Ok(new ExecuteApprovedResponse(
            process.Id,
            $"Execution started for {approvedCount} approved posts"));
    }
}

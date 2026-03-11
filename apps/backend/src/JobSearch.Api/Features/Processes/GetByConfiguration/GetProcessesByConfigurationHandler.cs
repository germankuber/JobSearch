using JobSearch.Api.Interfaces;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Processes.GetByConfiguration;

public class GetProcessesByConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetProcessesByConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetProcessesByConfigurationQuery request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (configuration is null)
            return Results.NotFound(new { Message = $"Configuration {request.ConfigurationId} not found" });

        // Use projection to only load the counts, not all the data
        var processDtos = await dbContext.JobApplicationProcesses
            .Where(p => p.ConfigurationId == request.ConfigurationId)
            .OrderByDescending(p => p.StartedAt)
            .Select(p => new ProcessSummaryDto(
                p.Id,
                p.StartedAt,
                p.FinishedAt,
                p.Status,
                p.AppliedJobs.Count,
                p.AppliedJobs.Count(aj => aj.Status == AppliedJobStatus.Applied),
                p.AppliedJobs.Count(aj => aj.Status == AppliedJobStatus.NeedsAnswers),
                p.AppliedJobs.Count(aj => aj.Status == AppliedJobStatus.AlreadyApplied),
                p.AppliedJobs.Count(aj => aj.Status == AppliedJobStatus.Error),
                p.AppliedJobs
                    .SelectMany(aj => aj.AppliedJobQuestions)
                    .Select(ajq => ajq.FormQuestion)
                    .Distinct()
                    .Count(q => q.Status == FormQuestionStatus.Pending)
            ))
            .ToListAsync(cancellationToken);

        return Results.Ok(new GetProcessesByConfigurationResponse(
            configuration.Id,
            configuration.Name,
            processDtos));
    }
}

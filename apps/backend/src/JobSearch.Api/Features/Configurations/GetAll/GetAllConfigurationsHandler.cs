using JobSearch.Api.Interfaces;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Configurations.GetAll;

public class GetAllConfigurationsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAllConfigurationsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAllConfigurationsQuery request, CancellationToken cancellationToken)
    {
        var configurations = await dbContext.Configurations
            .Include(c => c.Provider)
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ConfigurationDto(
                c.Id,
                c.Name,
                c.Description,
                c.Provider.Name,
                c.ProviderId,
                c.CreatedAt,
                c.JobApplicationProcesses
                    .SelectMany(p => p.AppliedJobs)
                    .SelectMany(aj => aj.AppliedJobQuestions)
                    .Select(ajq => ajq.FormQuestion)
                    .Where(fq => fq.Status == FormQuestionStatus.Pending)
                    .Distinct()
                    .Count(),
                c.JobApplicationProcesses.Count,
                c.JobApplicationProcesses.SelectMany(p => p.AppliedJobs).Count()))
            .ToListAsync(cancellationToken);

        return Results.Ok(new GetAllConfigurationsResponse(configurations));
    }
}

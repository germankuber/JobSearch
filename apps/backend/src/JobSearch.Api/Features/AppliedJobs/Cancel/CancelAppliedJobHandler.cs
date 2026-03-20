using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.AppliedJobs.Cancel;

public class CancelAppliedJobHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CancelAppliedJobCommand, IResult>
{
    public async Task<IResult> OnHandle(CancelAppliedJobCommand request, CancellationToken cancellationToken)
    {
        var appliedJob = await dbContext.AppliedJobs
            .FirstOrDefaultAsync(aj => aj.Id == request.Id, cancellationToken);

        if (appliedJob is null)
            return Results.NotFound(new { Message = $"Applied job {request.Id} not found" });

        appliedJob.Status = AppliedJobStatus.Cancelled;

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.Ok(new { Message = "Applied job cancelled successfully" });
    }
}

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.Processes.GetAppliedJobs;

public class GetAppliedJobsHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAppliedJobsQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAppliedJobsQuery request, CancellationToken cancellationToken)
    {
        var process = await dbContext.Processes
            .FirstOrDefaultAsync(p => p.Id == request.ProcessId, cancellationToken);

        if (process is null)
            return Results.NotFound(new { Message = $"Process {request.ProcessId} not found" });

        var query = dbContext.AppliedJobs
            .Where(aj => aj.ProcessId == request.ProcessId);

        // Apply filters
        if (request.Status.HasValue)
            query = query.Where(aj => aj.Status == request.Status.Value);

        if (!string.IsNullOrWhiteSpace(request.JobTitle))
            query = query.Where(aj => aj.JobTitle != null &&
                aj.JobTitle.ToLower().Contains(request.JobTitle.ToLower()));

        if (!string.IsNullOrWhiteSpace(request.Company))
            query = query.Where(aj => aj.Company != null &&
                aj.Company.ToLower().Contains(request.Company.ToLower()));

        // Get total count for pagination
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

        // Apply pagination
        var appliedJobs = await query
            .OrderByDescending(aj => aj.AppliedAt)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(aj => new AppliedJobDto(
                aj.Id,
                aj.Url,
                aj.JobTitle,
                aj.Company,
                aj.Status,
                aj.AppliedAt,
                aj.AppliedJobQuestions.Count,
                aj.AppliedJobQuestions.Count(q => q.FormQuestion.Status == FormQuestionStatus.Pending),
                aj.AppliedJobQuestions.Count(q => q.FormQuestion.Status == FormQuestionStatus.Answered)
            ))
            .ToListAsync(cancellationToken);

        var pagination = new PaginationInfo(
            request.PageNumber,
            request.PageSize,
            totalCount,
            totalPages);

        return Results.Ok(new GetAppliedJobsResponse(
            process.Id,
            process.StartedAt,
            process.FinishedAt,
            process.Status,
            appliedJobs,
            pagination));
    }
}

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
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
            .Include(c => c.Provider)
            .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (configuration is null)
            return Results.NotFound(new { Message = $"Configuration {request.ConfigurationId} not found" });

        var query = dbContext.Processes
            .Where(p => p.ConfigurationId == request.ConfigurationId);

        // Apply status filter
        if (request.Status.HasValue)
            query = query.Where(p => p.Status == request.Status.Value);

        // Get total count for pagination
        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = request.PageSize > 0
            ? (int)Math.Ceiling((double)totalCount / request.PageSize)
            : 0;

        // Apply pagination and projection based on provider type
        var isLinkedInFeed = configuration.Provider?.Name == ProviderType.LinkedInFeed;

        List<ProcessSummaryDto> processDtos;

        if (isLinkedInFeed)
        {
            processDtos = await query
                .OrderByDescending(p => p.StartedAt)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(p => new ProcessSummaryDto(
                    p.Id,
                    p.StartedAt,
                    p.FinishedAt,
                    p.Status,
                    p.ProcessedFeedPosts.Count,
                    p.ProcessedFeedPosts.Count(fp => fp.Status == LinkedInProcessedFeedPostStatus.Executed || fp.Status == LinkedInProcessedFeedPostStatus.Approved),
                    p.ProcessedFeedPosts.Count(fp => fp.Status == LinkedInProcessedFeedPostStatus.PendingApproval),
                    p.ProcessedFeedPosts.Count(fp => fp.Status == LinkedInProcessedFeedPostStatus.Rejected), // Rejected
                    0, // ErrorCount - not applicable for feed
                    0  // PendingQuestionsCount - not applicable for feed
                ))
                .ToListAsync(cancellationToken);
        }
        else
        {
            processDtos = await query
                .OrderByDescending(p => p.StartedAt)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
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
        }

        var pagination = new ProcessesPaginationInfo(
            request.PageNumber,
            request.PageSize,
            totalCount,
            totalPages);

        // Get count of approved posts pending execution (only for LinkedInFeed)
        var pendingApprovedCount = 0;
        if (isLinkedInFeed)
        {
            pendingApprovedCount = await dbContext.LinkedInProcessedFeedPosts
                .CountAsync(p => p.ConfigurationId == request.ConfigurationId
                              && p.Status == LinkedInProcessedFeedPostStatus.Approved,
                          cancellationToken);
        }

        return Results.Ok(new GetProcessesByConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Provider?.Name ?? ProviderType.LinkedIn,
            processDtos,
            pagination,
            pendingApprovedCount));
    }
}

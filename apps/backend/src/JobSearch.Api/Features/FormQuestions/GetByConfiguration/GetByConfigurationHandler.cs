using System.Text.Json;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.FormQuestions.GetByConfiguration;

public class GetByConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetByConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetByConfigurationQuery request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.Configurations
            .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (configuration is null)
            return Results.NotFound(new { Message = $"Configuration {request.ConfigurationId} not found" });

        // Get all questions linked to this configuration through the job application chain
        // Include applied jobs info and filter out questions that are ONLY linked to cancelled jobs
        var questionsWithJobs = await dbContext.AppliedJobQuestions
            .Where(ajq => ajq.AppliedJob.Process.ConfigurationId == request.ConfigurationId)
            .Select(ajq => new
            {
                Question = ajq.FormQuestion,
                AppliedJob = ajq.AppliedJob
            })
            .ToListAsync(cancellationToken);

        // Group by question and include applied jobs
        var groupedQuestions = questionsWithJobs
            .GroupBy(x => x.Question.Id)
            .Select(g => new
            {
                Question = g.First().Question,
                AppliedJobs = g.Select(x => x.AppliedJob).Distinct().ToList()
            })
            .ToList();

        // Filter: if onlyPending, exclude questions that are ONLY linked to cancelled jobs
        var filteredQuestions = groupedQuestions.Where(q =>
        {
            // Filter by pending status if requested
            if (request.OnlyPending)
            {
                if (q.Question.Status != FormQuestionStatus.Pending &&
                    q.Question.Status != FormQuestionStatus.AnswerInvalid)
                    return false;
            }

            // Exclude questions where ALL related jobs are cancelled
            var hasNonCancelledJob = q.AppliedJobs.Any(aj => aj.Status != AppliedJobStatus.Cancelled);
            return hasNonCancelledJob;
        }).ToList();

        // Pagination
        var totalCount = filteredQuestions.Count;
        var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);
        var page = Math.Max(1, Math.Min(request.Page, totalPages > 0 ? totalPages : 1));

        var pagedQuestions = filteredQuestions
            .OrderByDescending(q => q.Question.FirstSeenAt)
            .Skip((page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        var questionDtos = pagedQuestions.Select(q => new ConfigurationFormQuestionDto(
            q.Question.Id,
            q.Question.QuestionText,
            q.Question.FieldType,
            ParseOptions(q.Question.Options),
            q.Question.Answer,
            q.Question.Status,
            q.Question.Scope,
            q.Question.FirstSeenAt,
            q.Question.ValidationError,
            q.AppliedJobs
                .Where(aj => aj.Status != AppliedJobStatus.Cancelled) // Only show non-cancelled jobs
                .Select(aj => new AppliedJobSummaryDto(
                    aj.Id,
                    aj.JobTitle,
                    aj.Company,
                    aj.Status))
                .ToList()
        )).ToList();

        return Results.Ok(new GetByConfigurationResponse(
            configuration.Id,
            configuration.Name,
            questionDtos,
            page,
            request.PageSize,
            totalCount,
            totalPages));
    }

    private static List<string>? ParseOptions(string? optionsJson)
    {
        if (string.IsNullOrWhiteSpace(optionsJson))
            return null;

        try
        {
            return JsonSerializer.Deserialize<List<string>>(optionsJson);
        }
        catch
        {
            return null;
        }
    }
}

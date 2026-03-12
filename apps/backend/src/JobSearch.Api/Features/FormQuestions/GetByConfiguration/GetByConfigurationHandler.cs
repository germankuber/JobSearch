using System.Text.Json;
using JobSearch.Api.Interfaces;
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
        var query = dbContext.AppliedJobQuestions
            .Where(ajq => ajq.AppliedJob.JobApplicationProcess.ConfigurationId == request.ConfigurationId)
            .Select(ajq => ajq.FormQuestion)
            .Distinct();

        // Filter by pending status if requested (includes AnswerInvalid so users can fix validation errors)
        if (request.OnlyPending)
            query = query.Where(q => q.Status == FormQuestionStatus.Pending ||
                                     q.Status == FormQuestionStatus.AnswerInvalid);

        var questions = await query
            .OrderByDescending(q => q.FirstSeenAt)
            .ToListAsync(cancellationToken);

        var questionDtos = questions.Select(q => new ConfigurationFormQuestionDto(
            q.Id,
            q.QuestionText,
            q.FieldType,
            ParseOptions(q.Options),
            q.Answer,
            q.Status,
            q.Scope,
            q.FirstSeenAt,
            q.ValidationError
        )).ToList();

        return Results.Ok(new GetByConfigurationResponse(
            configuration.Id,
            configuration.Name,
            questionDtos));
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

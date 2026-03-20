using System.Text.Json;
using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.AppliedJobs.GetById;

public class GetAppliedJobByIdHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetAppliedJobByIdQuery, IResult>
{
    public async Task<IResult> OnHandle(GetAppliedJobByIdQuery request, CancellationToken cancellationToken)
    {
        var appliedJob = await dbContext.AppliedJobs
            .Include(aj => aj.Process)
                .ThenInclude(p => p.Configuration)
            .Include(aj => aj.AppliedJobQuestions)
                .ThenInclude(ajq => ajq.FormQuestion)
            .FirstOrDefaultAsync(aj => aj.Id == request.Id, cancellationToken);

        if (appliedJob is null)
            return Results.NotFound(new { Message = $"Applied job {request.Id} not found" });

        var questions = appliedJob.AppliedJobQuestions
            .Select(ajq => new AppliedJobQuestionDto(
                ajq.FormQuestion.Id,
                ajq.FormQuestion.QuestionText,
                ajq.FormQuestion.FieldType,
                ParseOptions(ajq.FormQuestion.Options),
                ajq.FormQuestion.Answer,
                ajq.FormQuestion.Status))
            .ToList();

        var response = new GetAppliedJobByIdResponse(
            appliedJob.Id,
            appliedJob.Url,
            appliedJob.JobTitle,
            appliedJob.Company,
            appliedJob.Status,
            appliedJob.Error,
            appliedJob.JobDescription,
            appliedJob.AppliedAt,
            appliedJob.ProcessId,
            appliedJob.Process.ConfigurationId,
            appliedJob.Process.Configuration.Name,
            questions);

        return Results.Ok(response);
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

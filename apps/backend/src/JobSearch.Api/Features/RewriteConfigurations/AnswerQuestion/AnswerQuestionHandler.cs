using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.RewriteConfigurations.AnswerQuestion;

public class AnswerQuestionHandler(
    ApplicationDbContext dbContext,
    ITextProcessingService textProcessingService)
    : IRequestHandler<AnswerQuestionCommand, IResult>
{
    public async Task<IResult> OnHandle(AnswerQuestionCommand request, CancellationToken cancellationToken)
    {
        // Fetch the question with its related applied jobs
        var question = await dbContext.FormQuestions
            .Include(q => q.AppliedJobQuestions)
                .ThenInclude(ajq => ajq.AppliedJob)
            .FirstOrDefaultAsync(q => q.Id == request.QuestionId, cancellationToken);

        if (question is null)
            return Results.NotFound(new { Message = $"Question {request.QuestionId} not found" });

        var config = await dbContext.RewriteConfigurations
            .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (config is null)
            return Results.NotFound(new { Message = $"Rewrite configuration {request.ConfigurationId} not found" });

        if (string.IsNullOrEmpty(config.PatternsText))
            return Results.BadRequest(new { Message = "Configuration has no patterns defined. Please add patterns first." });

        // Get job description from the first related applied job that has one
        var jobDescription = question.AppliedJobQuestions
            .Select(ajq => ajq.AppliedJob?.JobDescription)
            .FirstOrDefault(jd => !string.IsNullOrWhiteSpace(jd));

        // Get resume text if available
        var resume = await dbContext.Resumes.FirstOrDefaultAsync(cancellationToken);
        var resumeText = resume?.ExtractedText;

        try
        {
            var answer = await textProcessingService.AnswerQuestionAsync(
                question.QuestionText,
                config.PatternsText,
                config.Description ?? "General question answering",
                request.TargetLanguage,
                jobDescription,
                resumeText,
                cancellationToken);

            return Results.Ok(new AnswerQuestionResponse(
                question.QuestionText,
                answer,
                config.Id,
                config.Name));
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { Message = ex.Message });
        }
    }
}

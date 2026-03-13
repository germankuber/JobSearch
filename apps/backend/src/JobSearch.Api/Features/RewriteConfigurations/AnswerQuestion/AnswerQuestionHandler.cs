using JobSearch.Api.Interfaces;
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
        var config = await dbContext.RewriteConfigurations
            .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (config is null)
            return Results.NotFound(new { Message = $"Rewrite configuration {request.ConfigurationId} not found" });

        if (string.IsNullOrEmpty(config.PatternsText))
            return Results.BadRequest(new { Message = "Configuration has no patterns defined. Please add patterns first." });

        try
        {
            var answer = await textProcessingService.AnswerQuestionAsync(
                request.Question,
                config.PatternsText,
                config.Description ?? "General question answering",
                request.TargetLanguage,
                cancellationToken);

            return Results.Ok(new AnswerQuestionResponse(
                request.Question,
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

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.RewriteConfigurations.Rewrite;

public class RewriteTextHandler(
    ApplicationDbContext dbContext,
    ITextProcessingService textProcessingService)
    : IRequestHandler<RewriteTextCommand, IResult>
{
    public async Task<IResult> OnHandle(RewriteTextCommand request, CancellationToken cancellationToken)
    {
        var config = await dbContext.RewriteConfigurations
            .FirstOrDefaultAsync(c => c.Id == request.ConfigurationId, cancellationToken);

        if (config is null)
            return Results.NotFound(new { Message = $"Rewrite configuration {request.ConfigurationId} not found" });

        if (string.IsNullOrEmpty(config.PatternsText))
            return Results.BadRequest(new { Message = "Configuration has no patterns defined. Please add patterns first." });

        try
        {
            var rewrittenText = await textProcessingService.RewriteTextAsync(
                request.Text,
                config.PatternsText,
                config.Description ?? "General rewriting",
                request.TargetLanguage,
                cancellationToken);

            return Results.Ok(new RewriteTextResponse(
                request.Text,
                rewrittenText,
                config.Id,
                config.Name));
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { Message = ex.Message });
        }
    }
}

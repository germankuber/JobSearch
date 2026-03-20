using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.RewriteConfigurations.UpdatePatterns;

public class UpdateRewriteConfigurationPatternsHandler(
    ApplicationDbContext dbContext,
    ITextProcessingService textProcessingService)
    : IRequestHandler<UpdateRewriteConfigurationPatternsCommand, IResult>
{
    public async Task<IResult> OnHandle(
        UpdateRewriteConfigurationPatternsCommand request,
        CancellationToken cancellationToken)
    {
        var config = await dbContext.RewriteConfigurations
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (config is null)
            return Results.NotFound(new { Message = $"Rewrite configuration {request.Id} not found" });

        try
        {
            // Use AI to extract and consolidate writing patterns
            var consolidatedPatterns = await textProcessingService.ExtractWritingPatternsAsync(
                config.PatternsText ?? string.Empty,
                request.NewContent,
                config.Description ?? "General text rewriting",
                cancellationToken);

            config.PatternsText = consolidatedPatterns;
            config.UpdatedAt = DateTime.UtcNow;

            await dbContext.SaveChangesAsync(cancellationToken);

            var response = new UpdateRewriteConfigurationPatternsResponse(
                config.Id,
                config.Name,
                config.Description,
                config.PatternsText,
                config.UpdatedAt.Value);

            return Results.Ok(response);
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { Message = ex.Message });
        }
    }
}

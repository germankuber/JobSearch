using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Api.Services.AI;

namespace JobSearch.Api.Features.RewriteConfigurations.Standardize;

public class StandardizeTextHandler(ITextProcessingService textProcessingService)
    : IRequestHandler<StandardizeTextCommand, IResult>
{
    public async Task<IResult> OnHandle(StandardizeTextCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var standardizedText = await textProcessingService.StandardizeTextAsync(
                request.Text,
                request.TargetLanguage,
                cancellationToken);

            return Results.Ok(new StandardizeTextResponse(request.Text, standardizedText));
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { Message = ex.Message });
        }
    }
}

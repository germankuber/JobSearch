using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.RewriteConfigurations.GetById;

public class GetRewriteConfigurationByIdHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetRewriteConfigurationByIdQuery, IResult>
{
    public async Task<IResult> OnHandle(GetRewriteConfigurationByIdQuery request, CancellationToken cancellationToken)
    {
        var config = await dbContext.RewriteConfigurations
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (config is null)
            return Results.NotFound(new { Message = $"Rewrite configuration {request.Id} not found" });

        var response = new GetRewriteConfigurationByIdResponse(
            config.Id,
            config.Name,
            config.Description,
            config.PatternsText,
            config.CreatedAt,
            config.UpdatedAt);

        return Results.Ok(response);
    }
}

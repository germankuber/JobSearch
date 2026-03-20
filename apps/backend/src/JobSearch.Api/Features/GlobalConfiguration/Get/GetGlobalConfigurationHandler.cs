using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.GlobalConfiguration.Get;

public class GetGlobalConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetGlobalConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetGlobalConfigurationQuery request, CancellationToken cancellationToken)
    {
        var config = await dbContext.GlobalConfigurations
            .FirstOrDefaultAsync(cancellationToken);

        if (config == null)
            return Results.NotFound("Global configuration not found");

        var response = new GetGlobalConfigurationResponse(
            config.Id,
            config.OpenAiApiKey,
            config.CreatedAt,
            config.UpdatedAt);

        return Results.Ok(response);
    }
}

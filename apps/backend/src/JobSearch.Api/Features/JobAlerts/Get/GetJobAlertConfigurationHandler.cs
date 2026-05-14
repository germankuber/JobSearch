using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.JobAlerts.Get;

public class GetJobAlertConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<GetJobAlertConfigurationQuery, IResult>
{
    public async Task<IResult> OnHandle(GetJobAlertConfigurationQuery request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.JobAlertConfigurations
            .Include(c => c.ConfigurationProviders)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration is null)
        {
            return Results.NotFound($"Configuration with ID {request.Id} not found");
        }

        var response = new GetJobAlertConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            configuration.ConfigurationProviders.Select(cp => cp.JobAlertProviderId).ToList(),
            configuration.IncludeKeywords,
            configuration.ExcludeKeywords,
            configuration.AiFilteringPrompt,
            configuration.ScoreThreshold,
            configuration.IsActive,
            configuration.CreatedAt,
            configuration.UpdatedAt,
            configuration.LinkedInSearchUrl,
            configuration.LinkedInKeywords,
            configuration.LinkedInLocation);

        return Results.Ok(response);
    }
}

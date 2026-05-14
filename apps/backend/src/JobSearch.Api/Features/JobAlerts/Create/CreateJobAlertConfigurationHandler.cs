using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.JobAlerts.Create;

public class CreateJobAlertConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<CreateJobAlertConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(CreateJobAlertConfigurationCommand request, CancellationToken cancellationToken)
    {
        // Validate that at least one provider is selected
        if (request.ProviderIds.Count == 0)
        {
            return Results.BadRequest("At least one provider must be selected");
        }

        // Validate that all provider IDs exist
        var existingProviderIds = await dbContext.JobAlertProviders
            .Where(p => request.ProviderIds.Contains(p.Id))
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);

        var missingProviderIds = request.ProviderIds.Except(existingProviderIds).ToList();
        if (missingProviderIds.Count > 0)
        {
            return Results.BadRequest($"Invalid provider IDs: {string.Join(", ", missingProviderIds)}");
        }

        var configuration = new JobAlertConfiguration
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Description = request.Description,
            IsActive = request.IsActive,
            IncludeKeywords = request.IncludeKeywords ?? [],
            ExcludeKeywords = request.ExcludeKeywords ?? [],
            AiFilteringPrompt = request.AiFilteringPrompt,
            ScoreThreshold = request.ScoreThreshold,
            LinkedInSearchUrl = NullIfBlank(request.LinkedInSearchUrl),
            LinkedInKeywords = NullIfBlank(request.LinkedInKeywords),
            LinkedInLocation = NullIfBlank(request.LinkedInLocation),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Create the many-to-many relationships
        foreach (var providerId in request.ProviderIds)
        {
            configuration.ConfigurationProviders.Add(new JobAlertConfigurationProvider
            {
                Id = Guid.NewGuid(),
                JobAlertConfigurationId = configuration.Id,
                JobAlertProviderId = providerId,
                CreatedAt = DateTime.UtcNow
            });
        }

        dbContext.JobAlertConfigurations.Add(configuration);
        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new CreateJobAlertConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            request.ProviderIds,
            configuration.IncludeKeywords,
            configuration.ExcludeKeywords,
            configuration.AiFilteringPrompt,
            configuration.ScoreThreshold,
            configuration.IsActive,
            configuration.CreatedAt,
            configuration.LinkedInSearchUrl,
            configuration.LinkedInKeywords,
            configuration.LinkedInLocation);

        return Results.Created($"/api/job-alerts/configurations/{configuration.Id}", response);
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

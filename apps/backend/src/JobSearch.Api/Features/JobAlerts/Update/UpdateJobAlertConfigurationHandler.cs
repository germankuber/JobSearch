using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using JobSearch.Data;
using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Features.JobAlerts.Update;

public class UpdateJobAlertConfigurationHandler(ApplicationDbContext dbContext)
    : IRequestHandler<UpdateJobAlertConfigurationCommand, IResult>
{
    public async Task<IResult> OnHandle(UpdateJobAlertConfigurationCommand request, CancellationToken cancellationToken)
    {
        var configuration = await dbContext.JobAlertConfigurations
            .Include(c => c.ConfigurationProviders)
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (configuration is null)
        {
            return Results.NotFound($"Configuration with ID {request.Id} not found");
        }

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

        // Update basic properties
        configuration.Name = request.Name;
        configuration.Description = request.Description;
        configuration.IsActive = request.IsActive;
        configuration.IncludeKeywords = request.IncludeKeywords ?? [];
        configuration.ExcludeKeywords = request.ExcludeKeywords ?? [];
        configuration.AiFilteringPrompt = request.AiFilteringPrompt;
        configuration.ScoreThreshold = request.ScoreThreshold;
        configuration.LinkedInSearchUrl = NullIfBlank(request.LinkedInSearchUrl);
        configuration.LinkedInKeywords = NullIfBlank(request.LinkedInKeywords);
        configuration.LinkedInLocation = NullIfBlank(request.LinkedInLocation);
        configuration.UpdatedAt = DateTime.UtcNow;

        // Update providers - remove old and add new
        var currentProviderIds = configuration.ConfigurationProviders
            .Select(cp => cp.JobAlertProviderId)
            .ToHashSet();

        var providersToRemove = configuration.ConfigurationProviders
            .Where(cp => !request.ProviderIds.Contains(cp.JobAlertProviderId))
            .ToList();

        var providerIdsToAdd = request.ProviderIds
            .Where(id => !currentProviderIds.Contains(id))
            .ToList();

        foreach (var provider in providersToRemove)
        {
            configuration.ConfigurationProviders.Remove(provider);
        }

        foreach (var providerId in providerIdsToAdd)
        {
            configuration.ConfigurationProviders.Add(new JobAlertConfigurationProvider
            {
                JobAlertConfigurationId = configuration.Id,
                JobAlertProviderId = providerId,
                CreatedAt = DateTime.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var response = new UpdateJobAlertConfigurationResponse(
            configuration.Id,
            configuration.Name,
            configuration.Description,
            request.ProviderIds,
            configuration.IncludeKeywords,
            configuration.ExcludeKeywords,
            configuration.AiFilteringPrompt,
            configuration.ScoreThreshold,
            configuration.IsActive,
            configuration.UpdatedAt,
            configuration.LinkedInSearchUrl,
            configuration.LinkedInKeywords,
            configuration.LinkedInLocation);

        return Results.Ok(response);
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

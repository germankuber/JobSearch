using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.JobAlerts.Update;

public static class Endpoint
{
    public static void MapUpdateJobAlertConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/job-alerts/configurations/{id:guid}",
            async (Guid id, UpdateJobAlertConfigurationRequest request, IDispatcher dispatcher) =>
                await dispatcher.Send(new UpdateJobAlertConfigurationCommand(
                    id,
                    request.Name,
                    request.Description,
                    request.ProviderIds,
                    request.IncludeKeywords,
                    request.ExcludeKeywords,
                    request.AiFilteringPrompt,
                    request.ScoreThreshold,
                    request.IsActive,
                    request.LinkedInSearchUrl,
                    request.LinkedInKeywords,
                    request.LinkedInLocation)))
            .WithName(nameof(JobAlertsEndpointNames.UpdateJobAlertConfiguration))
            .WithTags(nameof(JobAlertsTags.JobAlerts))
            .Produces<UpdateJobAlertConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status400BadRequest);
}

public record UpdateJobAlertConfigurationRequest(
    string Name,
    string? Description,
    List<Guid> ProviderIds,
    List<string> IncludeKeywords,
    List<string> ExcludeKeywords,
    string? AiFilteringPrompt,
    int ScoreThreshold,
    bool IsActive,
    string? LinkedInSearchUrl = null,
    string? LinkedInKeywords = null,
    string? LinkedInLocation = null);

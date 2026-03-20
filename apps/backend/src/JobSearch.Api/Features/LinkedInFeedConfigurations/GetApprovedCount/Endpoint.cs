using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetApprovedCount;

public static class Endpoint
{
    public static void MapGetApprovedCountEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/linkedin-feed/{configurationId:guid}/approved-count",
            async (Guid configurationId, IDispatcher dispatcher) =>
                await dispatcher.Send(new GetApprovedCountQuery(configurationId)))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.GetApprovedCount))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<GetApprovedCountResponse>(StatusCodes.Status200OK);
}

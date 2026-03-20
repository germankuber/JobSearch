using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetAll;

public static class Endpoint
{
    public static void MapGetAllLinkedInPublishConfigurationsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/linkedin-publish/configurations", async (IDispatcher dispatcher) =>
            await dispatcher.Send(new GetAllLinkedInPublishConfigurationsQuery()))
            .WithName(nameof(LinkedInPublishConfigurationsEndpointNames.GetAllLinkedInPublishConfigurations))
            .WithTags(nameof(LinkedInPublishConfigurationsTags.LinkedInPublishConfigurations))
            .Produces<GetAllLinkedInPublishConfigurationsResponse>(StatusCodes.Status200OK);
}

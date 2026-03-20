using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.GetById;

public static class Endpoint
{
    public static void MapGetLinkedInPublishConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/linkedin-publish/configurations/{id:guid}", async (Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new GetLinkedInPublishConfigurationQuery(id)))
            .WithName(nameof(LinkedInPublishConfigurationsEndpointNames.GetLinkedInPublishConfiguration))
            .WithTags(nameof(LinkedInPublishConfigurationsTags.LinkedInPublishConfigurations))
            .Produces<GetLinkedInPublishConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

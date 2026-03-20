using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations.Create;

public static class Endpoint
{
    public static void MapCreateLinkedInPublishConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/linkedin-publish/configurations", async (CreateLinkedInPublishConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(LinkedInPublishConfigurationsEndpointNames.CreateLinkedInPublishConfiguration))
            .WithTags(nameof(LinkedInPublishConfigurationsTags.LinkedInPublishConfigurations))
            .Produces<CreateLinkedInPublishConfigurationResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest);
}

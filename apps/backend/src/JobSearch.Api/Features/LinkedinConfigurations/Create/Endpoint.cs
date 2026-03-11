using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.LinkedinConfigurations.Create;

public static class Endpoint
{
    public static void MapCreateLinkedinConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/linkedin-configurations", async (CreateLinkedinConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(LinkedinConfigurationsEndpointNames.CreateLinkedinConfiguration))
            .WithTags(nameof(LinkedinConfigurationsTags.LinkedinConfigurations))
            .Produces<CreateLinkedinConfigurationResponse>(StatusCodes.Status201Created);
}

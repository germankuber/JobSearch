using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Configurations.Execute;

public static class Endpoint
{
    public static void MapExecuteConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/configurations/{id:guid}/execute", async (Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new ExecuteConfigurationCommand(id)))
            .WithName(nameof(ConfigurationsEndpointNames.ExecuteConfiguration))
            .WithTags(nameof(ConfigurationsTags.Configurations))
            .Produces<ExecuteConfigurationResponse>(StatusCodes.Status200OK)
            .Produces<ExecuteConfigurationResponse>(StatusCodes.Status404NotFound)
            .Produces<ExecuteConfigurationResponse>(StatusCodes.Status400BadRequest);
}

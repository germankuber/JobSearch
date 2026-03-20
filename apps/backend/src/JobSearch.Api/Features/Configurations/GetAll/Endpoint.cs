using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Configurations.GetAll;

public static class Endpoint
{
    public static void MapGetAllConfigurationsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations", async (IDispatcher dispatcher) =>
            await dispatcher.Send(new GetAllConfigurationsQuery()))
            .WithName(nameof(ConfigurationsEndpointNames.GetAllConfigurations))
            .WithTags(nameof(ConfigurationsTags.Configurations))
            .Produces<GetAllConfigurationsResponse>(StatusCodes.Status200OK);
}

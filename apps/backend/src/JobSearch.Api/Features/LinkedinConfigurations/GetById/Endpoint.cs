using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedinConfigurations.GetById;

public static class Endpoint
{
    public static void MapGetLinkedinConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/linkedin/{id:guid}", async (Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new GetLinkedinConfigurationQuery(id)))
            .WithName(nameof(LinkedinConfigurationsEndpointNames.GetLinkedinConfiguration))
            .WithTags(nameof(LinkedinConfigurationsTags.LinkedinConfigurations))
            .Produces<GetLinkedinConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

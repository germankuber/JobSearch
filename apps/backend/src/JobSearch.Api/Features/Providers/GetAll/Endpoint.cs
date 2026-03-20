using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.Providers.GetAll;

public static class Endpoint
{
    public static void MapGetAllProvidersEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/providers", async (IDispatcher dispatcher) =>
            await dispatcher.Send(new GetAllProvidersQuery()))
            .WithName(nameof(ProvidersEndpointNames.GetAllProviders))
            .WithTags(nameof(ProvidersTags.Providers))
            .Produces<GetAllProvidersResponse>(StatusCodes.Status200OK);
}

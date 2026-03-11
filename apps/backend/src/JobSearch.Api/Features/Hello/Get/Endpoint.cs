using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Hello.Get;

public static class Endpoint
{
    public static void MapGetHelloEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/hello", async (IDispatcher dispatcher) =>
            await dispatcher.Send(new GetHelloQuery()))
            .WithName(nameof(HelloEndpointNames.GetHello))
            .WithTags(nameof(HelloTags.Hello))
            .Produces<GetHelloResponse>(StatusCodes.Status200OK)
            .AllowAnonymous();
}

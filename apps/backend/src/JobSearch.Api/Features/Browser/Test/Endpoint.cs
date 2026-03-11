using JobSearch.Api.Interfaces;

namespace JobSearch.Api.Features.Browser.Test;

public static class Endpoint
{
    public static void MapTestBrowserEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/browser/test", async (TestBrowserCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(BrowserEndpointNames.TestBrowser))
            .WithTags(nameof(BrowserTags.Playwright))
            .Produces<TestBrowserResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .AllowAnonymous();
}

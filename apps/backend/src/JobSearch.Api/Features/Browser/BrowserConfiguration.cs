using JobSearch.Api.Features.Browser.Test;

namespace JobSearch.Api.Features.Browser;

public enum BrowserEndpointNames
{
    TestBrowser
}

public enum BrowserTags
{
    Browser,
    Playwright
}

public static class BrowserConfiguration
{
    public static IEndpointRouteBuilder MapBrowserFeature(this IEndpointRouteBuilder app)
    {
        app.MapTestBrowserEndpoint();
        return app;
    }
}

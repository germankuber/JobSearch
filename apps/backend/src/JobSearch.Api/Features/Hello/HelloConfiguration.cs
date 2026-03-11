using JobSearch.Api.Features.Hello.Get;

namespace JobSearch.Api.Features.Hello;

public enum HelloEndpointNames
{
    GetHello
}

public enum HelloTags
{
    Hello
}

public static class HelloConfiguration
{
    public static IEndpointRouteBuilder MapHelloFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetHelloEndpoint();
        return app;
    }
}

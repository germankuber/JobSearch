using JobSearch.Api.Features.Providers.GetAll;

namespace JobSearch.Api.Features.Providers;

public enum ProvidersEndpointNames
{
    GetAllProviders
}

public enum ProvidersTags
{
    Providers
}

public static class ProvidersConfiguration
{
    public static IEndpointRouteBuilder MapProvidersFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetAllProvidersEndpoint();
        return app;
    }
}

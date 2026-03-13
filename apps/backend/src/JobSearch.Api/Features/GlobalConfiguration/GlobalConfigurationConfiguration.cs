using JobSearch.Api.Features.GlobalConfiguration.Create;
using JobSearch.Api.Features.GlobalConfiguration.Get;
using JobSearch.Api.Features.GlobalConfiguration.Update;

namespace JobSearch.Api.Features.GlobalConfiguration;

public enum GlobalConfigurationEndpointNames
{
    GetGlobalConfiguration,
    CreateGlobalConfiguration,
    UpdateGlobalConfiguration
}

public enum GlobalConfigurationTags
{
    GlobalConfiguration
}

public static class GlobalConfigurationConfiguration
{
    public static IEndpointRouteBuilder MapGlobalConfigurationFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetGlobalConfigurationEndpoint();
        app.MapCreateGlobalConfigurationEndpoint();
        app.MapUpdateGlobalConfigurationEndpoint();
        return app;
    }
}

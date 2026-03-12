using JobSearch.Api.Features.RemoteYeahConfigurations.Create;
using JobSearch.Api.Features.RemoteYeahConfigurations.GetById;
using JobSearch.Api.Features.RemoteYeahConfigurations.Update;

namespace JobSearch.Api.Features.RemoteYeahConfigurations;

public enum RemoteYeahConfigurationsEndpointNames
{
    CreateRemoteYeahConfiguration,
    GetRemoteYeahConfiguration,
    UpdateRemoteYeahConfiguration
}

public enum RemoteYeahConfigurationsTags
{
    RemoteYeahConfigurations
}

public static class RemoteYeahConfigurationsConfiguration
{
    public static IEndpointRouteBuilder MapRemoteYeahConfigurationsFeature(this IEndpointRouteBuilder app)
    {
        app.MapCreateRemoteYeahConfigurationEndpoint();
        app.MapGetRemoteYeahConfigurationEndpoint();
        app.MapUpdateRemoteYeahConfigurationEndpoint();
        return app;
    }
}

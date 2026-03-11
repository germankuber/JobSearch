using JobSearch.Api.Features.Configurations.Execute;
using JobSearch.Api.Features.Configurations.GetAll;

namespace JobSearch.Api.Features.Configurations;

public enum ConfigurationsEndpointNames
{
    GetAllConfigurations,
    ExecuteConfiguration
}

public enum ConfigurationsTags
{
    Configurations
}

public static class ConfigurationsFeatureExtensions
{
    public static IEndpointRouteBuilder MapConfigurationsFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetAllConfigurationsEndpoint();
        app.MapExecuteConfigurationEndpoint();
        return app;
    }
}

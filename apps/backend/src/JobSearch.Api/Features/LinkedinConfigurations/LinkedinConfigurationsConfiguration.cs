using JobSearch.Api.Features.LinkedinConfigurations.Create;
using JobSearch.Api.Features.LinkedinConfigurations.GetById;
using JobSearch.Api.Features.LinkedinConfigurations.Update;

namespace JobSearch.Api.Features.LinkedinConfigurations;

public enum LinkedinConfigurationsEndpointNames
{
    CreateLinkedinConfiguration,
    GetLinkedinConfiguration,
    UpdateLinkedinConfiguration
}

public enum LinkedinConfigurationsTags
{
    LinkedinConfigurations
}

public static class LinkedinConfigurationsConfiguration
{
    public static IEndpointRouteBuilder MapLinkedinConfigurationsFeature(this IEndpointRouteBuilder app)
    {
        app.MapCreateLinkedinConfigurationEndpoint();
        app.MapGetLinkedinConfigurationEndpoint();
        app.MapUpdateLinkedinConfigurationEndpoint();
        return app;
    }
}

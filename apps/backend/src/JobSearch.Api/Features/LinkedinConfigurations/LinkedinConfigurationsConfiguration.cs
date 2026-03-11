using JobSearch.Api.Features.LinkedinConfigurations.Create;

namespace JobSearch.Api.Features.LinkedinConfigurations;

public enum LinkedinConfigurationsEndpointNames
{
    CreateLinkedinConfiguration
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
        return app;
    }
}

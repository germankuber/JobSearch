using JobSearch.Api.Features.LinkedInFeedConfigurations.Create;
using JobSearch.Api.Features.LinkedInFeedConfigurations.GetById;
using JobSearch.Api.Features.LinkedInFeedConfigurations.Update;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations;

public enum LinkedInFeedConfigurationsEndpointNames
{
    CreateLinkedInFeedConfiguration,
    GetLinkedInFeedConfiguration,
    UpdateLinkedInFeedConfiguration
}

public enum LinkedInFeedConfigurationsTags
{
    LinkedInFeedConfigurations
}

public static class LinkedInFeedConfigurationsConfiguration
{
    public static IEndpointRouteBuilder MapLinkedInFeedConfigurationsFeature(this IEndpointRouteBuilder app)
    {
        app.MapCreateLinkedInFeedConfigurationEndpoint();
        app.MapGetLinkedInFeedConfigurationEndpoint();
        app.MapUpdateLinkedInFeedConfigurationEndpoint();
        return app;
    }
}

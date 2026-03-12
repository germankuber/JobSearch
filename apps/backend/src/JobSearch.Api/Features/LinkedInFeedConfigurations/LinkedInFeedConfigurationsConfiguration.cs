using JobSearch.Api.Features.LinkedInFeedConfigurations.Create;
using JobSearch.Api.Features.LinkedInFeedConfigurations.GetById;
using JobSearch.Api.Features.LinkedInFeedConfigurations.Update;
using JobSearch.Api.Features.LinkedInFeedConfigurations.GetApprovedCount;
using JobSearch.Api.Features.LinkedInFeedConfigurations.ExecuteApproved;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations;

public enum LinkedInFeedConfigurationsEndpointNames
{
    CreateLinkedInFeedConfiguration,
    GetLinkedInFeedConfiguration,
    UpdateLinkedInFeedConfiguration,
    GetApprovedCount,
    ExecuteApproved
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
        app.MapGetApprovedCountEndpoint();
        app.MapExecuteApprovedEndpoint();
        return app;
    }
}

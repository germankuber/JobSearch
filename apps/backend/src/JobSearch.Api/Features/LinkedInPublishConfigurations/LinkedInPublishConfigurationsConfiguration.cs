using JobSearch.Api.Features.LinkedInPublishConfigurations.Create;
using JobSearch.Api.Features.LinkedInPublishConfigurations.Delete;
using JobSearch.Api.Features.LinkedInPublishConfigurations.GetAll;
using JobSearch.Api.Features.LinkedInPublishConfigurations.GetById;
using JobSearch.Api.Features.LinkedInPublishConfigurations.TestGenerate;
using JobSearch.Api.Features.LinkedInPublishConfigurations.TestGeneratePreview;
using JobSearch.Api.Features.LinkedInPublishConfigurations.Update;

namespace JobSearch.Api.Features.LinkedInPublishConfigurations;

public enum LinkedInPublishConfigurationsEndpointNames
{
    GetAllLinkedInPublishConfigurations,
    GetLinkedInPublishConfiguration,
    CreateLinkedInPublishConfiguration,
    UpdateLinkedInPublishConfiguration,
    DeleteLinkedInPublishConfiguration,
    TestGenerateLinkedInPublishContent,
    TestGeneratePreview
}

public enum LinkedInPublishConfigurationsTags
{
    LinkedInPublishConfigurations
}

public static class LinkedInPublishConfigurationsFeatureExtensions
{
    public static IEndpointRouteBuilder MapLinkedInPublishConfigurationsFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetAllLinkedInPublishConfigurationsEndpoint();
        app.MapGetLinkedInPublishConfigurationEndpoint();
        app.MapCreateLinkedInPublishConfigurationEndpoint();
        app.MapUpdateLinkedInPublishConfigurationEndpoint();
        app.MapDeleteLinkedInPublishConfigurationEndpoint();
        app.MapTestGenerateLinkedInPublishContentEndpoint();
        app.MapTestGeneratePreviewEndpoint();
        return app;
    }
}

using JobSearch.Api.Features.LinkedInFeedConfigurations.Create;
using JobSearch.Api.Features.LinkedInFeedConfigurations.GetById;
using JobSearch.Api.Features.LinkedInFeedConfigurations.Update;
using JobSearch.Api.Features.LinkedInFeedConfigurations.GetApprovedCount;
using JobSearch.Api.Features.LinkedInFeedConfigurations.ExecuteApproved;
using JobSearch.Api.Features.LinkedInFeedConfigurations.TestFiltering;
using JobSearch.Api.Features.LinkedInFeedConfigurations.TestComment;
using JobSearch.Api.Features.LinkedInFeedConfigurations.GetAuthorActions;
using JobSearch.Api.Features.LinkedInFeedConfigurations.GetProcessedFeedPosts;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations;

public enum LinkedInFeedConfigurationsEndpointNames
{
    CreateLinkedInFeedConfiguration,
    GetLinkedInFeedConfiguration,
    UpdateLinkedInFeedConfiguration,
    GetApprovedCount,
    ExecuteApproved,
    TestAiFiltering,
    TestAiComment,
    GetAuthorActions,
    GetProcessedFeedPosts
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
        app.MapTestAiFilteringEndpoint();
        app.MapTestAiCommentEndpoint();
        app.MapGetAuthorActionsEndpoint();
        app.MapGetProcessedFeedPostsEndpoint();
        return app;
    }
}

using JobSearch.Api.Features.TwitterFeedConfigurations.Create;
using JobSearch.Api.Features.TwitterFeedConfigurations.GetById;
using JobSearch.Api.Features.TwitterFeedConfigurations.Update;
using JobSearch.Api.Features.TwitterFeedConfigurations.TestFiltering;
using JobSearch.Api.Features.TwitterFeedConfigurations.TestReply;
using JobSearch.Api.Features.TwitterFeedConfigurations.GetAuthorActions;
using JobSearch.Api.Features.TwitterFeedConfigurations.GetProcessedPosts;

namespace JobSearch.Api.Features.TwitterFeedConfigurations;

public enum TwitterFeedConfigurationsEndpointNames
{
    CreateTwitterFeedConfiguration,
    GetTwitterFeedConfiguration,
    UpdateTwitterFeedConfiguration,
    TestTwitterAiFiltering,
    TestTwitterAiReply,
    GetTwitterAuthorActions,
    GetTwitterProcessedPosts
}

public enum TwitterFeedConfigurationsTags
{
    TwitterFeedConfigurations
}

public static class TwitterFeedConfigurationsConfiguration
{
    public static IEndpointRouteBuilder MapTwitterFeedConfigurationsFeature(this IEndpointRouteBuilder app)
    {
        app.MapCreateTwitterFeedConfigurationEndpoint();
        app.MapGetTwitterFeedConfigurationEndpoint();
        app.MapUpdateTwitterFeedConfigurationEndpoint();
        app.MapTestAiFilteringEndpoint();
        app.MapTestAiReplyEndpoint();
        app.MapGetAuthorActionsEndpoint();
        app.MapGetProcessedPostsEndpoint();
        return app;
    }
}

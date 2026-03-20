using JobSearch.Api.Features.Configurations;
using JobSearch.Api.Features.Debug.TestAshby;
using JobSearch.Api.Features.Debug.TestBrowserConnection;
using JobSearch.Api.Features.Debug.TestRemoteYeah;
using JobSearch.Api.Features.FormQuestions;
using JobSearch.Api.Features.FuzzyMatching.Test;
using JobSearch.Api.Features.FuzzyMatching.ExtractKeywords;
using JobSearch.Api.Features.JobAlerts;
using JobSearch.Api.Features.JobOffers.GetAll;
using JobSearch.Api.Features.LinkedinConfigurations;
using JobSearch.Api.Features.LinkedInFeedConfigurations;
using JobSearch.Api.Features.TwitterFeedConfigurations;
using JobSearch.Api.Features.LinkedInPublishConfigurations;
using JobSearch.Api.Features.LinkedInPublishLinks;
using JobSearch.Api.Features.Processes;
using JobSearch.Api.Features.Providers;
using JobSearch.Api.Features.RemoteYeahConfigurations;
using JobSearch.Api.Features.Resume;
using JobSearch.Api.Features.GlobalConfiguration;
using JobSearch.Api.Features.AppliedJobs;
using JobSearch.Api.Features.RewriteConfigurations;

namespace JobSearch.Api.Configuration;

public static class FeaturesConfiguration
{
    public static IEndpointRouteBuilder MapFeatures(this IEndpointRouteBuilder app) =>
        app.MapProvidersFeature()
           .MapConfigurationsFeature()
           .MapLinkedinConfigurationsFeature()
           .MapLinkedInFeedConfigurationsFeature()
           .MapTwitterFeedConfigurationsFeature()
           .MapLinkedInPublishConfigurationsFeature()
           .MapLinkedInPublishLinksFeature()
           .MapRemoteYeahConfigurationsFeature()
           .MapJobAlertsFeature()
           .MapJobOffersFeature()
           .MapFormQuestionsFeature()
           .MapProcessesFeature()
           .MapResumeFeature()
           .MapGlobalConfigurationFeature()
           .MapAppliedJobsFeature()
           .MapRewriteConfigurationsFeature()
           .MapFuzzyMatchingFeature()
           .MapDebugFeature();

    private static IEndpointRouteBuilder MapFuzzyMatchingFeature(this IEndpointRouteBuilder app)
    {
        app.MapTestFuzzyMatchingEndpoint();
        app.MapExtractKeywordsEndpoint();
        return app;
    }

    private static IEndpointRouteBuilder MapDebugFeature(this IEndpointRouteBuilder app)
    {
        app.MapTestAshbyEndpoint();
        app.MapTestBrowserConnectionEndpoint();
        app.MapTestRemoteYeahEndpoint();
        return app;
    }

    private static IEndpointRouteBuilder MapJobOffersFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetAllJobOffersEndpoint();
        return app;
    }
}

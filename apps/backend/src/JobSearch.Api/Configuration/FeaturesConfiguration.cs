using JobSearch.Api.Features.Browser;
using JobSearch.Api.Features.Hello;
using JobSearch.Api.Features.LinkedinConfigurations;
using JobSearch.Api.Features.Providers;

namespace JobSearch.Api.Configuration;

public static class FeaturesConfiguration
{
    public static IEndpointRouteBuilder MapFeatures(this IEndpointRouteBuilder app) =>
        app.MapHelloFeature()
           .MapBrowserFeature()
           .MapProvidersFeature()
           .MapLinkedinConfigurationsFeature();
}

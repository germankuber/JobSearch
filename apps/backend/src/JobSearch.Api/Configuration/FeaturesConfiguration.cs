using JobSearch.Api.Features.Browser;
using JobSearch.Api.Features.Hello;

namespace JobSearch.Api.Configuration;

public static class FeaturesConfiguration
{
    public static IEndpointRouteBuilder MapFeatures(this IEndpointRouteBuilder app) =>
        app.MapHelloFeature()
           .MapBrowserFeature();
}

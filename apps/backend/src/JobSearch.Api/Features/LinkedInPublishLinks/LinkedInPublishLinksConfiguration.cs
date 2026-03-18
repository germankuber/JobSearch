using JobSearch.Api.Features.LinkedInPublishLinks.Create;
using JobSearch.Api.Features.LinkedInPublishLinks.Delete;
using JobSearch.Api.Features.LinkedInPublishLinks.GetAll;
using JobSearch.Api.Features.LinkedInPublishLinks.PublishNow;
using JobSearch.Api.Features.LinkedInPublishLinks.Reorder;
using JobSearch.Api.Features.LinkedInPublishLinks.Update;

namespace JobSearch.Api.Features.LinkedInPublishLinks;

public enum LinkedInPublishLinksEndpointNames
{
    GetAllLinkedInPublishLinks,
    CreateLinkedInPublishLink,
    UpdateLinkedInPublishLink,
    DeleteLinkedInPublishLink,
    PublishNowLinkedInPublishLink,
    ReorderLinkedInPublishLinks
}

public enum LinkedInPublishLinksTags
{
    LinkedInPublishLinks
}

public static class LinkedInPublishLinksFeatureExtensions
{
    public static IEndpointRouteBuilder MapLinkedInPublishLinksFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetAllLinkedInPublishLinksEndpoint();
        app.MapCreateLinkedInPublishLinkEndpoint();
        app.MapUpdateLinkedInPublishLinkEndpoint();
        app.MapDeleteLinkedInPublishLinkEndpoint();
        app.MapPublishNowLinkedInPublishLinkEndpoint();
        app.MapReorderLinkedInPublishLinksEndpoint();
        return app;
    }
}

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetAuthorActions;

public static class Endpoint
{
    public static void MapGetAuthorActionsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/linkedin-feed/author-actions", async (
            IDispatcher dispatcher,
            Guid? configurationId = null,
            int page = 1,
            int pageSize = 50) =>
                await dispatcher.Send(new GetAuthorActionsQuery(configurationId, page, pageSize)))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.GetAuthorActions))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<GetAuthorActionsResponse>(StatusCodes.Status200OK);
}

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.GetById;

public static class Endpoint
{
    public static void MapGetLinkedInFeedConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/linkedin-feed/{id:guid}", async (Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new GetLinkedInFeedConfigurationQuery(id)))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.GetLinkedInFeedConfiguration))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<GetLinkedInFeedConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

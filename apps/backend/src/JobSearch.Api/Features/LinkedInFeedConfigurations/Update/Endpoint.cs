using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.Update;

public static class Endpoint
{
    public static void MapUpdateLinkedInFeedConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/configurations/linkedin-feed/{id:guid}", async (Guid id, UpdateLinkedInFeedConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command with { Id = id }))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.UpdateLinkedInFeedConfiguration))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<UpdateLinkedInFeedConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

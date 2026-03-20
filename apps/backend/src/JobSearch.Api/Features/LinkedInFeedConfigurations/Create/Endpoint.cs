using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.Create;

public static class Endpoint
{
    public static void MapCreateLinkedInFeedConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/configurations/linkedin-feed", async (CreateLinkedInFeedConfigurationCommand command, IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.CreateLinkedInFeedConfiguration))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<CreateLinkedInFeedConfigurationResponse>(StatusCodes.Status201Created);
}

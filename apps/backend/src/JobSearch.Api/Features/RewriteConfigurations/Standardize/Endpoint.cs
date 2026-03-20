using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.Standardize;

public static class Endpoint
{
    public static void MapStandardizeTextEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/rewrite-configurations/standardize",
            async (StandardizeTextCommand command, IDispatcher dispatcher) =>
                await dispatcher.Send(command))
            .WithName(nameof(RewriteConfigurationsEndpointNames.StandardizeText))
            .WithTags(nameof(RewriteConfigurationsTags.RewriteConfigurations))
            .Produces<StandardizeTextResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);
}

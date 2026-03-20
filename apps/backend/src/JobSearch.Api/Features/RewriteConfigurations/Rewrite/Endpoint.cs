using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.Rewrite;

public static class Endpoint
{
    public static void MapRewriteTextEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/rewrite-configurations/rewrite",
            async (RewriteTextCommand command, IDispatcher dispatcher) =>
                await dispatcher.Send(command))
            .WithName(nameof(RewriteConfigurationsEndpointNames.RewriteText))
            .WithTags(nameof(RewriteConfigurationsTags.RewriteConfigurations))
            .Produces<RewriteTextResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status400BadRequest);
}

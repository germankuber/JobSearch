using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.Create;

public static class Endpoint
{
    public static void MapCreateRewriteConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/rewrite-configurations",
            async (CreateRewriteConfigurationCommand command, IDispatcher dispatcher) =>
                await dispatcher.Send(command))
            .WithName(nameof(RewriteConfigurationsEndpointNames.CreateRewriteConfiguration))
            .WithTags(nameof(RewriteConfigurationsTags.RewriteConfigurations))
            .Produces<CreateRewriteConfigurationResponse>(StatusCodes.Status201Created);
}

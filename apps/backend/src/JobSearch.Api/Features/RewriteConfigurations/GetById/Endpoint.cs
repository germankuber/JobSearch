using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.GetById;

public static class Endpoint
{
    public static void MapGetRewriteConfigurationByIdEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/rewrite-configurations/{id:guid}",
            async (Guid id, IDispatcher dispatcher) =>
                await dispatcher.Send(new GetRewriteConfigurationByIdQuery(id)))
            .WithName(nameof(RewriteConfigurationsEndpointNames.GetRewriteConfigurationById))
            .WithTags(nameof(RewriteConfigurationsTags.RewriteConfigurations))
            .Produces<GetRewriteConfigurationByIdResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

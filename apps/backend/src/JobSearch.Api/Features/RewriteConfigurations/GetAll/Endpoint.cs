using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.GetAll;

public static class Endpoint
{
    public static void MapGetAllRewriteConfigurationsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/rewrite-configurations",
            async (IDispatcher dispatcher) =>
                await dispatcher.Send(new GetAllRewriteConfigurationsQuery()))
            .WithName(nameof(RewriteConfigurationsEndpointNames.GetAllRewriteConfigurations))
            .WithTags(nameof(RewriteConfigurationsTags.RewriteConfigurations))
            .Produces<GetAllRewriteConfigurationsResponse>(StatusCodes.Status200OK);
}

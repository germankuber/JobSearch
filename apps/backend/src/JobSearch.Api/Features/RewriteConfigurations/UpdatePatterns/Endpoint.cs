using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.UpdatePatterns;

public static class Endpoint
{
    public static void MapUpdateRewriteConfigurationPatternsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/rewrite-configurations/{id:guid}/patterns",
            async (Guid id, UpdatePatternsRequest request, IDispatcher dispatcher) =>
                await dispatcher.Send(new UpdateRewriteConfigurationPatternsCommand(id, request.NewContent)))
            .WithName(nameof(RewriteConfigurationsEndpointNames.UpdateRewriteConfigurationPatterns))
            .WithTags(nameof(RewriteConfigurationsTags.RewriteConfigurations))
            .Produces<UpdateRewriteConfigurationPatternsResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status400BadRequest);
}

public record UpdatePatternsRequest(string NewContent);

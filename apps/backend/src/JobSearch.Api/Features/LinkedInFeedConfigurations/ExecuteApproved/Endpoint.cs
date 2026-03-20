using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.LinkedInFeedConfigurations.ExecuteApproved;

public static class Endpoint
{
    public static void MapExecuteApprovedEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/configurations/linkedin-feed/{configurationId:guid}/execute-approved",
            async (Guid configurationId, IDispatcher dispatcher) =>
                await dispatcher.Send(new ExecuteApprovedCommand(configurationId)))
            .WithName(nameof(LinkedInFeedConfigurationsEndpointNames.ExecuteApproved))
            .WithTags(nameof(LinkedInFeedConfigurationsTags.LinkedInFeedConfigurations))
            .Produces<ExecuteApprovedResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status400BadRequest);
}

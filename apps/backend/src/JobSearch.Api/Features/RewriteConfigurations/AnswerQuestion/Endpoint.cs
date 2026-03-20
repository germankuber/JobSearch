using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.RewriteConfigurations.AnswerQuestion;

public static class Endpoint
{
    public static void MapAnswerQuestionEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/rewrite-configurations/answer-question",
            async (AnswerQuestionCommand command, IDispatcher dispatcher) =>
                await dispatcher.Send(command))
            .WithName(nameof(RewriteConfigurationsEndpointNames.AnswerQuestion))
            .WithTags(nameof(RewriteConfigurationsTags.RewriteConfigurations))
            .Produces<AnswerQuestionResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status400BadRequest);
}

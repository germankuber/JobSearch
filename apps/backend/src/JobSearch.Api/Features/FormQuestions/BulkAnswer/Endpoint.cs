using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.BulkAnswer;

public static class Endpoint
{
    public static void MapBulkAnswerQuestionsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/form-questions/bulk-answer", async (
            BulkAnswerQuestionsCommand command,
            IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(FormQuestionsEndpointNames.BulkAnswerQuestions))
            .WithTags(nameof(FormQuestionsTags.FormQuestions))
            .Produces<BulkAnswerQuestionsResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);
}

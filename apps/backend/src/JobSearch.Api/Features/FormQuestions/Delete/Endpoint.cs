using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.Delete;

public static class Endpoint
{
    public static void MapDeleteFormQuestionEndpoint(this IEndpointRouteBuilder app) =>
        app.MapDelete("/api/form-questions/{id:guid}", async (Guid id, IDispatcher dispatcher) =>
            await dispatcher.Send(new DeleteFormQuestionCommand(id)))
            .WithName(nameof(FormQuestionsEndpointNames.DeleteFormQuestion))
            .WithTags(nameof(FormQuestionsTags.FormQuestions))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
}

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.Answer;

public static class Endpoint
{
    public static void MapAnswerFormQuestionEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPut("/api/form-questions/{id:guid}/answer", async (Guid id, AnswerFormQuestionRequest request, IDispatcher dispatcher) =>
            await dispatcher.Send(new AnswerFormQuestionCommand(
                id,
                request.Answer,
                request.Scope,
                request.ProviderId,
                request.ConfigurationId)))
            .WithName(nameof(FormQuestionsEndpointNames.AnswerFormQuestion))
            .WithTags(nameof(FormQuestionsTags.FormQuestions))
            .Produces<AnswerFormQuestionResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

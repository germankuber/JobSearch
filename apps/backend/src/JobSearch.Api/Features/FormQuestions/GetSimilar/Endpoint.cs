using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.GetSimilar;

public static class Endpoint
{
    public static void MapGetSimilarQuestionsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/form-questions/{questionId:guid}/similar", async (
            Guid questionId,
            int? threshold,
            IDispatcher dispatcher) =>
            await dispatcher.Send(new GetSimilarQuestionsQuery(questionId, threshold ?? 90)))
            .WithName(nameof(FormQuestionsEndpointNames.GetSimilarQuestions))
            .WithTags(nameof(FormQuestionsTags.FormQuestions))
            .Produces<GetSimilarQuestionsResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.GetPending;

public static class Endpoint
{
    public static void MapGetPendingFormQuestionsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/form-questions/pending", async (IDispatcher dispatcher) =>
            await dispatcher.Send(new GetPendingFormQuestionsQuery()))
            .WithName(nameof(FormQuestionsEndpointNames.GetPendingFormQuestions))
            .WithTags(nameof(FormQuestionsTags.FormQuestions))
            .Produces<GetPendingFormQuestionsResponse>(StatusCodes.Status200OK);
}

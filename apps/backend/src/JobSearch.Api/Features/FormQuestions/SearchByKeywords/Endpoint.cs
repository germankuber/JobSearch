using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.SearchByKeywords;

public static class Endpoint
{
    public static void MapSearchByKeywordsEndpoint(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/form-questions/search-by-keywords", async (
            SearchByKeywordsCommand command,
            IDispatcher dispatcher) =>
            await dispatcher.Send(command))
            .WithName(nameof(FormQuestionsEndpointNames.SearchByKeywords))
            .WithTags(nameof(FormQuestionsTags.FormQuestions))
            .Produces<SearchByKeywordsResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);
}

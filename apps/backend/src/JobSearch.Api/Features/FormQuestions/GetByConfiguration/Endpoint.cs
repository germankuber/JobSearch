using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;

namespace JobSearch.Api.Features.FormQuestions.GetByConfiguration;

public static class Endpoint
{
    public static void MapGetByConfigurationEndpoint(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/configurations/{configurationId:guid}/questions",
            async (Guid configurationId, bool? onlyPending, int? page, int? pageSize, IDispatcher dispatcher) =>
                await dispatcher.Send(new GetByConfigurationQuery(
                    configurationId,
                    onlyPending ?? true,
                    page ?? 1,
                    pageSize ?? 10)))
            .WithName(nameof(FormQuestionsEndpointNames.GetQuestionsByConfiguration))
            .WithTags(nameof(FormQuestionsTags.FormQuestions))
            .Produces<GetByConfigurationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
}

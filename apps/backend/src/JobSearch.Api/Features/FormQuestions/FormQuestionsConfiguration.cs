using JobSearch.Api.Features.FormQuestions.Answer;
using JobSearch.Api.Features.FormQuestions.BulkAnswer;
using JobSearch.Api.Features.FormQuestions.Delete;
using JobSearch.Api.Features.FormQuestions.GetByConfiguration;
using JobSearch.Api.Features.FormQuestions.GetPending;
using JobSearch.Api.Features.FormQuestions.GetSimilar;
using JobSearch.Api.Features.FormQuestions.SearchByKeywords;

namespace JobSearch.Api.Features.FormQuestions;

public enum FormQuestionsEndpointNames
{
    GetPendingFormQuestions,
    AnswerFormQuestion,
    GetQuestionsByConfiguration,
    DeleteFormQuestion,
    GetSimilarQuestions,
    BulkAnswerQuestions,
    SearchByKeywords
}

public enum FormQuestionsTags
{
    FormQuestions
}

public static class FormQuestionsFeatureExtensions
{
    public static IEndpointRouteBuilder MapFormQuestionsFeature(this IEndpointRouteBuilder app)
    {
        app.MapGetPendingFormQuestionsEndpoint();
        app.MapAnswerFormQuestionEndpoint();
        app.MapGetByConfigurationEndpoint();
        app.MapDeleteFormQuestionEndpoint();
        app.MapGetSimilarQuestionsEndpoint();
        app.MapBulkAnswerQuestionsEndpoint();
        app.MapSearchByKeywordsEndpoint();
        return app;
    }
}

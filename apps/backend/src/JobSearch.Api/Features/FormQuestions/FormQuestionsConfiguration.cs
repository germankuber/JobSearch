using JobSearch.Api.Features.FormQuestions.Answer;
using JobSearch.Api.Features.FormQuestions.Delete;
using JobSearch.Api.Features.FormQuestions.GetByConfiguration;
using JobSearch.Api.Features.FormQuestions.GetPending;

namespace JobSearch.Api.Features.FormQuestions;

public enum FormQuestionsEndpointNames
{
    GetPendingFormQuestions,
    AnswerFormQuestion,
    GetQuestionsByConfiguration,
    DeleteFormQuestion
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
        return app;
    }
}

using JobSearch.Api.Features.RewriteConfigurations.Create;
using JobSearch.Api.Features.RewriteConfigurations.GetAll;
using JobSearch.Api.Features.RewriteConfigurations.GetById;
using JobSearch.Api.Features.RewriteConfigurations.UpdatePatterns;
using JobSearch.Api.Features.RewriteConfigurations.Standardize;
using JobSearch.Api.Features.RewriteConfigurations.Rewrite;
using JobSearch.Api.Features.RewriteConfigurations.AnswerQuestion;

namespace JobSearch.Api.Features.RewriteConfigurations;

public enum RewriteConfigurationsEndpointNames
{
    CreateRewriteConfiguration,
    GetAllRewriteConfigurations,
    GetRewriteConfigurationById,
    UpdateRewriteConfigurationPatterns,
    StandardizeText,
    RewriteText,
    AnswerQuestion
}

public enum RewriteConfigurationsTags
{
    RewriteConfigurations
}

public static class RewriteConfigurationsConfiguration
{
    public static IEndpointRouteBuilder MapRewriteConfigurationsFeature(this IEndpointRouteBuilder app)
    {
        app.MapCreateRewriteConfigurationEndpoint();
        app.MapGetAllRewriteConfigurationsEndpoint();
        app.MapGetRewriteConfigurationByIdEndpoint();
        app.MapUpdateRewriteConfigurationPatternsEndpoint();
        app.MapStandardizeTextEndpoint();
        app.MapRewriteTextEndpoint();
        app.MapAnswerQuestionEndpoint();
        return app;
    }
}

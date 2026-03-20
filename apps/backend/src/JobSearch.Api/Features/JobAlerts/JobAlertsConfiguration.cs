using JobSearch.Api.Features.JobAlerts.Create;
using JobSearch.Api.Features.JobAlerts.GetAll;
using JobSearch.Api.Features.JobAlerts.GetAllProviders;
using JobSearch.Api.Features.JobAlerts.TestFiltering;

namespace JobSearch.Api.Features.JobAlerts;

public enum JobAlertsEndpointNames
{
    CreateJobAlertConfiguration,
    GetAllJobAlertConfigurations,
    GetAllJobAlertProviders,
    TestJobAlertFiltering
}

public enum JobAlertsTags
{
    JobAlerts
}

public static class JobAlertsConfiguration
{
    public static IEndpointRouteBuilder MapJobAlertsFeature(this IEndpointRouteBuilder app)
    {
        app.MapCreateJobAlertConfigurationEndpoint();
        app.MapGetAllJobAlertConfigurationsEndpoint();
        app.MapGetAllJobAlertProvidersEndpoint();
        app.MapTestJobAlertFilteringEndpoint();
        return app;
    }
}

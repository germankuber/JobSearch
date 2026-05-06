using JobSearch.Api.Features.JobAlerts.Create;
using JobSearch.Api.Features.JobAlerts.Get;
using JobSearch.Api.Features.JobAlerts.GetAll;
using JobSearch.Api.Features.JobAlerts.GetAllProviders;
using JobSearch.Api.Features.JobAlerts.Run;
using JobSearch.Api.Features.JobAlerts.TestFiltering;
using JobSearch.Api.Features.JobAlerts.Update;

namespace JobSearch.Api.Features.JobAlerts;

public enum JobAlertsEndpointNames
{
    CreateJobAlertConfiguration,
    GetJobAlertConfiguration,
    GetAllJobAlertConfigurations,
    GetAllJobAlertProviders,
    UpdateJobAlertConfiguration,
    TestJobAlertFiltering,
    RunJobAlert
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
        app.MapGetJobAlertConfigurationEndpoint();
        app.MapGetAllJobAlertConfigurationsEndpoint();
        app.MapGetAllJobAlertProvidersEndpoint();
        app.MapUpdateJobAlertConfigurationEndpoint();
        app.MapTestJobAlertFilteringEndpoint();
        app.MapRunJobAlertEndpoint();
        return app;
    }
}

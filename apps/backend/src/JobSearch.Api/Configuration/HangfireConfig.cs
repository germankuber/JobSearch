using Hangfire;
using Hangfire.PostgreSql;
using JobSearch.BackgroundServices;
using JobSearch.BackgroundServices.JobAlerts;

namespace JobSearch.Api.Configuration;

public static class HangfireConfig
{
    public static IServiceCollection ConfigureHangfire(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured");

        // Register JobAlerts settings
        services.Configure<JobAlertsSettings>(configuration.GetSection(JobAlertsSettings.SectionName));

        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));

        var jobAlertsSettings = configuration.GetSection(JobAlertsSettings.SectionName).Get<JobAlertsSettings>()
            ?? new JobAlertsSettings();

        // Default server for general jobs
        services.AddHangfireServer(options =>
        {
            options.Queues = [HangfireQueues.Default];
        });

        // Dedicated server for job offer processing with configurable workers
        services.AddHangfireServer(options =>
        {
            options.ServerName = "job-offer-processor";
            options.Queues = [HangfireQueues.JobOfferProcessing];
            options.WorkerCount = jobAlertsSettings.ProcessingWorkerCount;
        });

        return services;
    }

    public static IApplicationBuilder UseHangfireDashboard(this IApplicationBuilder app)
    {
        app.UseHangfireDashboard("/hangfire");
        return app;
    }
}

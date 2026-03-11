using JobSearch.Api.Infrastructure.Logging;
using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Browser.Popups;
using JobSearch.Api.Services.Executors;
using JobSearch.Api.Services.Jobs;

namespace JobSearch.Api.Configuration;

public static class ServicesConfiguration
{
    public static IServiceCollection ConfigureServices(this IServiceCollection services)
    {
        // Register StructuredLogger
        services.AddSingleton(typeof(IStructuredLogger<>), typeof(StructuredLogger<>));

        // Register Browser Automation
        services.AddSingleton<IBrowserAutomation, PlaywrightBrowserAutomation>();

        // Register Popup Handler
        services.AddScoped<LinkedinPopupHandler>();

        // Register Configuration Executors
        services.AddScoped<LinkedinConfigurationExecutor>();
        services.AddScoped<IConfigurationExecutorFactory, ConfigurationExecutorFactory>();

        // Register Background Job Services
        services.AddScoped<IJobApplicationBackgroundService, JobApplicationBackgroundService>();

        return services;
    }
}

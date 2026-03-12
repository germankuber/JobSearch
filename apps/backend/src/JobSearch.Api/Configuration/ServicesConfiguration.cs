using JobSearch.Api.Infrastructure.Logging;
using JobSearch.Api.Interfaces;
using JobSearch.Api.Services.Browser;
using JobSearch.Api.Services.Browser.Popups;
using JobSearch.Api.Services.Events;
using JobSearch.Api.Services.Executors;
using JobSearch.Api.Services.Jobs;
using JobSearch.Api.Services.Linkedin;
using JobSearch.Api.Services.Linkedin.FieldDetectors;
using JobSearch.Api.Services.Startup;

namespace JobSearch.Api.Configuration;

public static class ServicesConfiguration
{
    public static IServiceCollection ConfigureServices(this IServiceCollection services)
    {
        // Register StructuredLogger
        services.AddSingleton(typeof(IStructuredLogger<>), typeof(StructuredLogger<>));

        // Register Event Service for SSE
        services.AddSingleton<IJobProcessingEventService, JobProcessingEventService>();

        // Register Browser Automation
        services.AddSingleton<IBrowserAutomation, PlaywrightBrowserAutomation>();

        // Register Popup Handler
        services.AddScoped<LinkedinPopupHandler>();

        // Register Field Type Detectors (Chain of Responsibility)
        services.AddScoped<IFieldTypeDetector, SelectFieldDetector>();
        services.AddScoped<IFieldTypeDetector, TextFieldDetector>();
        services.AddScoped<IFieldTypeDetector, TextAreaFieldDetector>();
        services.AddScoped<IFieldTypeDetector, RadioFieldDetector>();
        services.AddScoped<IFieldTypeDetector, CheckboxFieldDetector>();
        services.AddScoped<FieldTypeDetectorChain>();

        // Register LinkedIn Services
        services.AddScoped<LinkedinFormExtractor>();
        services.AddScoped<LinkedinFormFiller>();

        // Register Configuration Executors
        services.AddScoped<LinkedinConfigurationExecutor>();
        services.AddScoped<IConfigurationExecutorFactory, ConfigurationExecutorFactory>();

        // Register Background Job Services
        services.AddScoped<IJobApplicationBackgroundService, JobApplicationBackgroundService>();

        // Register Startup Cleanup Service
        services.AddHostedService<StartupCleanupService>();

        return services;
    }
}

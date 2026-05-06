using Azure.Storage.Blobs;
using JobSearch.Infrastructure.Browser;
using JobSearch.Api.Services.Browser.Popups;
using JobSearch.Api.Services.Events;
using JobSearch.Api.Services.Executors;
using JobSearch.Api.Services.Executors.ExternalJobSites;
using JobSearch.Api.Services.Jobs;
using JobSearch.Api.Services.Linkedin;
using JobSearch.Api.Services.JobProcessing;
using JobSearch.Api.Services.Linkedin.FeedActions;
using JobSearch.Api.Services.Linkedin.FieldDetectors;
using JobSearch.Api.Services.Startup;
using JobSearch.Api.Services.Storage;
using JobSearch.Api.Services.AI;
using JobSearch.Api.Services.AI.Providers;
using JobSearch.Api.Services.LinkedInPublish;
using JobSearch.Api.Services.SearchFiltering;
using JobSearch.Api.Services.JobOfferProcessing;
using JobSearch.Infrastructure.JobOfferProcessing;
using JobSearch.Api.Services.TextExtraction;
using JobSearch.Api.Services.TextProcessing;
using JobSearch.BackgroundServices;
using JobSearch.Infrastructure;

namespace JobSearch.Api.Configuration;

public static class ServicesConfiguration
{
    public static IServiceCollection ConfigureServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Register Infrastructure (StructuredLogger, etc.)
        services.AddInfrastructure();

        // Register Background Services (JobAlerts, etc.)
        services.AddBackgroundServices();

        // Register Azure Blob Storage
        var azureStorageConnectionString = configuration["AzureStorage:ConnectionString"];
        services.AddSingleton(new BlobServiceClient(azureStorageConnectionString));
        services.AddScoped<IBlobStorageService, AzureBlobStorageService>();

        // Register Event Services for SSE
        services.AddSingleton<IJobProcessingEventService, JobProcessingEventService>();
        services.AddSingleton<IFeedProcessingEventService, FeedProcessingEventService>();

        // Register Shared Job Processing Services
        services.AddScoped<IJobFilteringService, JobFilteringService>();
        services.AddScoped<IJobProcessingTracker, JobProcessingTracker>();
        services.AddScoped<IPendingJobsProcessor, PendingJobsProcessor>();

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

        // Register Feed Actions (Strategy Pattern)
        services.AddScoped<IFeedAction, LikeFeedAction>();
        services.AddScoped<IFeedAction, CommentFeedAction>();
        services.AddScoped<IFeedAction, RepostFeedAction>();
        services.AddScoped<IFeedAction, RepostWithCommentFeedAction>();
        services.AddScoped<IFeedActionHandler, FeedActionHandler>();

        // Register Feed Post Repository (tracks processed posts)
        services.AddScoped<ILinkedInProcessedFeedPostRepository, LinkedInProcessedFeedPostRepository>();

        // Register Author Action Repository (tracks actions per author for cooldowns)
        services.AddScoped<ILinkedInFeedAuthorActionRepository, LinkedInFeedAuthorActionRepository>();

        // Register External Job Application Handlers
        services.AddScoped<AshbyFormExtractor>();
        services.AddScoped<AshbyFormStateDetector>();
        services.AddScoped<AshbyJobApplicationHandler>();
        services.AddScoped<GreenhouseFormExtractor>();
        services.AddScoped<GreenhouseFormStateDetector>();
        services.AddScoped<GreenhouseJobApplicationHandler>();
        services.AddScoped<IExternalJobApplicationHandlerFactory, ExternalJobApplicationHandlerFactory>();

        // Register Configuration Executors
        services.AddScoped<LinkedinConfigurationExecutor>();
        services.AddScoped<LinkedInFeedConfigurationExecutor>();
        services.AddScoped<RemoteYeahConfigurationExecutor>();
        services.AddScoped<TwitterFeedConfigurationExecutor>();
        services.AddScoped<ApprovedPostsExecutor>();
        services.AddScoped<IConfigurationExecutorFactory, ConfigurationExecutorFactory>();

        // Register Background Job Services
        services.AddScoped<IJobApplicationBackgroundService, JobApplicationBackgroundService>();

        // Register Startup Cleanup Service
        services.AddHostedService<StartupCleanupService>();

        // Register LinkedIn Publish Scheduler Service
        services.AddHostedService<LinkedInPublishSchedulerService>();

        // Register LinkedIn Post Publisher (uses browser automation)
        services.AddScoped<ILinkedInPostPublisher, LinkedInPostPublisher>();

        // Register AI Text Processing Service
        services.AddScoped<ITextProcessingService, SemanticKernelTextProcessingService>();

        // Register AI Completion Providers
        services.Configure<AiProviderSettings>(configuration.GetSection(AiProviderSettings.SectionName));
        services.AddScoped<OpenAiCompletionProvider>();
        services.AddHttpClient<OllamaCompletionProvider>(client =>
        {
            client.Timeout = TimeSpan.FromMinutes(5);
        });
        services.AddScoped<IAiCompletionProviderFactory, AiCompletionProviderFactory>();

        // Register LinkedIn Feed AI Service
        services.AddScoped<ILinkedInFeedAiService, LinkedInFeedAiService>();

        // Register Twitter Feed AI Service
        services.AddScoped<ITwitterFeedAiService, TwitterFeedAiService>();

        // Register HttpClient for external API calls
        services.AddHttpClient();

        // Register LinkedIn Publish AI Service
        services.AddScoped<ILinkedInPublishAiService, LinkedInPublishAiService>();

        // Register Search Filter Service (for job/content filtering with keywords and AI)
        services.AddScoped<ISearchFilterService, SearchFilterService>();

        // Register Resume Text Extraction Service
        services.AddScoped<IResumeTextExtractorService, ResumeTextExtractorService>();

        // Register Keyword Extractor Service
        services.AddSingleton<IKeywordExtractor, KeywordExtractor>();

        // Register Job Offer Processor (for Hangfire background jobs)
        services.AddScoped<IJobOfferProcessor, JobOfferProcessor>();

        return services;
    }
}

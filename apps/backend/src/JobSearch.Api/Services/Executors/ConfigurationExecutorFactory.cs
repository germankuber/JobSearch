using JobSearch.Data.Models;

namespace JobSearch.Api.Services.Executors;

public interface IConfigurationExecutorFactory
{
    IConfigurationExecutor? GetExecutor(ProviderType providerType);
}

public class ConfigurationExecutorFactory(IServiceProvider serviceProvider) : IConfigurationExecutorFactory
{
    public IConfigurationExecutor? GetExecutor(ProviderType providerType) =>
        providerType switch
        {
            ProviderType.LinkedIn => serviceProvider.GetRequiredService<LinkedinConfigurationExecutor>(),
            ProviderType.LinkedInFeed => serviceProvider.GetRequiredService<LinkedInFeedConfigurationExecutor>(),
            ProviderType.RemoteYeah => serviceProvider.GetRequiredService<RemoteYeahConfigurationExecutor>(),
            ProviderType.TwitterFeed => serviceProvider.GetRequiredService<TwitterFeedConfigurationExecutor>(),
            _ => null
        };
}

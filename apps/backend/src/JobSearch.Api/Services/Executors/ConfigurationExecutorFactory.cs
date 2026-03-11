using JobSearch.Data.Models;
using ConfigurationEntity = JobSearch.Data.Models.Configuration;

namespace JobSearch.Api.Services.Executors;

public interface IConfigurationExecutorFactory
{
    IConfigurationExecutor? GetExecutor(ConfigurationEntity configuration);
}

public class ConfigurationExecutorFactory(IServiceProvider serviceProvider) : IConfigurationExecutorFactory
{
    public IConfigurationExecutor? GetExecutor(ConfigurationEntity configuration) =>
        configuration.Provider.Name switch
        {
            ProviderType.LinkedIn => serviceProvider.GetRequiredService<LinkedinConfigurationExecutor>(),
            _ => null
        };
}

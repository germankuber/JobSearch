namespace JobSearch.Api.Services.Executors.ExternalJobSites;

public interface IExternalJobApplicationHandlerFactory
{
    IExternalJobApplicationHandler? GetHandler(string url);
}

public class ExternalJobApplicationHandlerFactory(IServiceProvider serviceProvider) : IExternalJobApplicationHandlerFactory
{
    private static readonly Dictionary<string, Type> DomainHandlers = new()
    {
        { "jobs.ashbyhq.com", typeof(AshbyJobApplicationHandler) },
        { "job-boards.greenhouse.io", typeof(GreenhouseJobApplicationHandler) }
    };

    public IExternalJobApplicationHandler? GetHandler(string url)
    {
        if (string.IsNullOrEmpty(url))
            return null;

        try
        {
            var uri = new Uri(url);
            var host = uri.Host.ToLowerInvariant();

            // Check if we have a handler for this domain
            foreach (var (domain, handlerType) in DomainHandlers)
            {
                if (host.Contains(domain))
                {
                    return (IExternalJobApplicationHandler)serviceProvider.GetRequiredService(handlerType);
                }
            }

            return null;
        }
        catch
        {
            return null;
        }
    }
}

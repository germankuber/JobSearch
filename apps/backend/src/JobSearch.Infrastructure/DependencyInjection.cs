using JobSearch.Infrastructure.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton(typeof(IStructuredLogger<>), typeof(StructuredLogger<>));

        return services;
    }
}

using JobSearch.Application.Interfaces;
using JobSearch.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IHelloService, HelloService>();

        return services;
    }
}

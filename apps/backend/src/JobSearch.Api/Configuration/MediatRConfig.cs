using JobSearch.Api.Interfaces;
using JobSearch.Infrastructure.Logging;
using SlimMessageBus.Host;
using SlimMessageBus.Host.Memory;

namespace JobSearch.Api.Configuration;

public static class MediatRConfig
{
    public static IServiceCollection ConfigureMediatR(this IServiceCollection services) =>
        services
            .AddSlimMessageBus(mbb => mbb
                .WithProviderMemory()
                .AutoDeclareFrom(typeof(Program).Assembly)
                .AddServicesFromAssembly(typeof(Program).Assembly))
            .AddScoped<IDispatcher, MediatorDispatcher>();
}

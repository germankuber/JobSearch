using JobSearch.Data;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Api.Configuration;

public static class EfCoreConfig
{
    public static IServiceCollection ConfigureEfCore(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, o => o.UseVector()));

        return services;
    }
}

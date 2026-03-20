using Microsoft.Extensions.DependencyInjection;

namespace JobSearch.Data.Seeds;

public static class DbSeederRunner
{
    public static async Task RunSeedsAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var seeders = new IDbSeeder[]
        {
            new JobAlertProviderSeeder()
        };

        foreach (var seeder in seeders)
        {
            await seeder.SeedAsync(context, cancellationToken);
        }
    }
}

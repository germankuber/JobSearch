using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace JobSearch.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Provider> Providers { get; set; }
    public DbSet<LinkedinConfiguration> LinkedinConfigurations { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        var isInMemory = Database.ProviderName == "Microsoft.EntityFrameworkCore.InMemory";

        if (!isInMemory)
        {
            builder.HasPostgresExtension("vector");
        }

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}

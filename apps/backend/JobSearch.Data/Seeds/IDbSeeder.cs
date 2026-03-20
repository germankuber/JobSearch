namespace JobSearch.Data.Seeds;

public interface IDbSeeder
{
    Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default);
}

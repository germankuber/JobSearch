using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class ProviderConfiguration : IEntityTypeConfiguration<Provider>
{
    public void Configure(EntityTypeBuilder<Provider> builder)
    {
        builder.ToTable("Providers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Seed data
        builder.HasData(
            new Provider
            {
                Id = ProviderIds.LinkedIn,
                Name = ProviderType.LinkedIn,
                Description = "LinkedIn job search provider",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Provider
            {
                Id = ProviderIds.LinkedInFeed,
                Name = ProviderType.LinkedInFeed,
                Description = "LinkedIn feed navigation and engagement provider",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Provider
            {
                Id = ProviderIds.RemoteYeah,
                Name = ProviderType.RemoteYeah,
                Description = "RemoteYeah remote job search provider",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Provider
            {
                Id = ProviderIds.TwitterFeed,
                Name = ProviderType.TwitterFeed,
                Description = "Twitter/X feed navigation and engagement provider",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}

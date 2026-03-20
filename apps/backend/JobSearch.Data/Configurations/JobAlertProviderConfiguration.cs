using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class JobAlertProviderConfiguration : IEntityTypeConfiguration<JobAlertProvider>
{
    public void Configure(EntityTypeBuilder<JobAlertProvider> builder)
    {
        builder.ToTable("JobAlertProviders");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(100);

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.Url)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(x => x.FetchType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Seed data
        builder.HasData(
            new JobAlertProvider
            {
                Id = JobAlertProviderIds.RemoteYeahRss,
                Name = JobAlertProviderType.RemoteYeahRss,
                Description = "RemoteYeah RSS feed for remote job listings",
                Url = "https://remoteyeah.com/rss.xml",
                FetchType = JobAlertFetchType.Rss,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}

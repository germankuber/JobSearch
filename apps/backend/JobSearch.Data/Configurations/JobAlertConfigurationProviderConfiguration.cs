using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class JobAlertConfigurationProviderConfiguration : IEntityTypeConfiguration<JobAlertConfigurationProvider>
{
    public void Configure(EntityTypeBuilder<JobAlertConfigurationProvider> builder)
    {
        builder.ToTable("JobAlertConfigurationProviders");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.JobAlertConfigurationId)
            .IsRequired();

        builder.Property(x => x.JobAlertProviderId)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        // Relationships
        builder.HasOne(x => x.JobAlertConfiguration)
            .WithMany(x => x.ConfigurationProviders)
            .HasForeignKey(x => x.JobAlertConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.JobAlertProvider)
            .WithMany(x => x.ConfigurationProviders)
            .HasForeignKey(x => x.JobAlertProviderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraint to prevent duplicate provider assignments
        builder.HasIndex(x => new { x.JobAlertConfigurationId, x.JobAlertProviderId })
            .IsUnique();
    }
}

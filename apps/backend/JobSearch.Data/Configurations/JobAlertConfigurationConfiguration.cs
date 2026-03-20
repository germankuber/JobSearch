using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class JobAlertConfigurationConfiguration : IEntityTypeConfiguration<JobAlertConfiguration>
{
    public void Configure(EntityTypeBuilder<JobAlertConfiguration> builder)
    {
        builder.ToTable("JobAlertConfigurations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(x => x.IncludeKeywords)
            .HasColumnType("jsonb");

        builder.Property(x => x.ExcludeKeywords)
            .HasColumnType("jsonb");

        builder.Property(x => x.AiFilteringPrompt);

        builder.Property(x => x.ScoreThreshold)
            .IsRequired()
            .HasDefaultValue(70);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .IsRequired();

        // Relationships
        builder.HasMany(x => x.JobOffers)
            .WithOne(x => x.JobAlertConfiguration)
            .HasForeignKey(x => x.JobAlertConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.ConfigurationProviders)
            .WithOne(x => x.JobAlertConfiguration)
            .HasForeignKey(x => x.JobAlertConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

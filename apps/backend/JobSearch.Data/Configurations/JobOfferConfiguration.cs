using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class JobOfferConfiguration : IEntityTypeConfiguration<JobOffer>
{
    public void Configure(EntityTypeBuilder<JobOffer> builder)
    {
        builder.ToTable("JobOffers");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(x => x.Url)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(x => x.UrlHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(x => x.RawContent);

        builder.Property(x => x.Source)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(x => x.IsProcessed)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.IsMatched)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(x => x.ScorePercentage);

        builder.Property(x => x.AiReasoning);

        builder.Property(x => x.FetchedAt)
            .IsRequired();

        builder.Property(x => x.ProcessedAt);

        builder.Property(x => x.JobAlertConfigurationId)
            .IsRequired();

        builder.Property(x => x.JobAlertProviderId)
            .IsRequired();

        // Relationships
        builder.HasOne(x => x.JobAlertConfiguration)
            .WithMany(x => x.JobOffers)
            .HasForeignKey(x => x.JobAlertConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.JobAlertProvider)
            .WithMany()
            .HasForeignKey(x => x.JobAlertProviderId)
            .OnDelete(DeleteBehavior.Restrict);

        // Index for deduplication per configuration
        builder.HasIndex(x => new { x.JobAlertConfigurationId, x.UrlHash })
            .IsUnique();

        // Index for querying unprocessed jobs
        builder.HasIndex(x => new { x.JobAlertConfigurationId, x.IsProcessed });
    }
}

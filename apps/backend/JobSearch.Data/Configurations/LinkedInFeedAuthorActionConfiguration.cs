using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class LinkedInFeedAuthorActionConfiguration : IEntityTypeConfiguration<LinkedInFeedAuthorAction>
{
    public void Configure(EntityTypeBuilder<LinkedInFeedAuthorAction> builder)
    {
        builder.HasKey(a => a.Id);

        builder.Property(a => a.AuthorUrn)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(a => a.AuthorName)
            .HasMaxLength(200);

        builder.Property(a => a.PostUrn)
            .HasMaxLength(200);

        builder.Property(a => a.ActionType)
            .IsRequired()
            .HasConversion<string>();

        builder.HasOne(a => a.Process)
            .WithMany()
            .HasForeignKey(a => a.ProcessId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Configuration)
            .WithMany()
            .HasForeignKey(a => a.ConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index for cooldown checks: AuthorUrn + ConfigurationId + ActionType + PerformedAt
        builder.HasIndex(a => new { a.AuthorUrn, a.ConfigurationId, a.ActionType, a.PerformedAt });

        // Index for querying by configuration
        builder.HasIndex(a => a.ConfigurationId);

        // Index for querying by process
        builder.HasIndex(a => a.ProcessId);

        // Index for time-based queries
        builder.HasIndex(a => a.PerformedAt);
    }
}

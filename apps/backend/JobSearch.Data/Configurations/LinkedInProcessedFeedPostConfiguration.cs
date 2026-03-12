using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class LinkedInProcessedFeedPostConfiguration : IEntityTypeConfiguration<LinkedInProcessedFeedPost>
{
    public void Configure(EntityTypeBuilder<LinkedInProcessedFeedPost> builder)
    {
        builder.HasKey(p => p.Id);

        builder.Property(p => p.PostUrn)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.PostUrnHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(p => p.PostTextPreview)
            .HasMaxLength(200);

        builder.Property(p => p.ActionType)
            .IsRequired()
            .HasConversion<string>();

        builder.Property(p => p.Status)
            .IsRequired()
            .HasConversion<string>();

        builder.HasOne(p => p.Process)
            .WithMany(p => p.ProcessedFeedPosts)
            .HasForeignKey(p => p.ProcessId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Configuration)
            .WithMany()
            .HasForeignKey(p => p.ConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index for quick lookups using hash: PostUrnHash + ConfigurationId + ActionType
        builder.HasIndex(p => new { p.PostUrnHash, p.ConfigurationId, p.ActionType })
            .IsUnique();

        // Index for querying by configuration
        builder.HasIndex(p => p.ConfigurationId);

        // Index for querying by process
        builder.HasIndex(p => p.ProcessId);
    }
}

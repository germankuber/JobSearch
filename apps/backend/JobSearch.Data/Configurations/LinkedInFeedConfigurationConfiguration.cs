using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class LinkedInFeedConfigurationConfiguration : IEntityTypeConfiguration<LinkedInFeedConfiguration>
{
    public void Configure(EntityTypeBuilder<LinkedInFeedConfiguration> builder)
    {
        builder.ToTable("LinkedInFeedConfigurations");

        builder.HasKey(x => x.Id);


        builder.Property(x => x.LikeEnabled)
            .IsRequired();

        builder.Property(x => x.LikeMode)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.CommentEnabled)
            .IsRequired();

        builder.Property(x => x.CommentMode)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.ShareEnabled)
            .IsRequired();

        builder.Property(x => x.ShareMode)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.ShareWithCommentEnabled)
            .IsRequired();

        builder.Property(x => x.ShareWithCommentMode)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(x => x.MaxLikesPerSession)
            .IsRequired();

        builder.Property(x => x.MaxCommentsPerSession)
            .IsRequired();

        builder.Property(x => x.MaxSharesPerSession)
            .IsRequired();

        builder.HasIndex(x => x.ConfigurationId)
            .IsUnique();
    }
}

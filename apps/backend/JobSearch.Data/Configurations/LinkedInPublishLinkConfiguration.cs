using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class LinkedInPublishLinkConfiguration : IEntityTypeConfiguration<LinkedInPublishLink>
{
    public void Configure(EntityTypeBuilder<LinkedInPublishLink> builder)
    {
        builder.ToTable("LinkedInPublishLinks");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Url)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(x => x.Title)
            .HasMaxLength(500);

        builder.Property(x => x.IsPublished)
            .IsRequired();

        builder.Property(x => x.LinkedInPostUrl)
            .HasMaxLength(2000);

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasIndex(x => x.ConfigurationId);
        builder.HasIndex(x => x.IsPublished);
        builder.HasIndex(x => new { x.ConfigurationId, x.IsPublished });
    }
}

using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class LinkedInPublishConfigurationConfiguration : IEntityTypeConfiguration<LinkedInPublishConfiguration>
{
    public void Configure(EntityTypeBuilder<LinkedInPublishConfiguration> builder)
    {
        builder.ToTable("LinkedInPublishConfigurations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Comments)
            .HasMaxLength(2000);

        builder.Property(x => x.Instructions)
            .IsRequired();

        builder.Property(x => x.PublishTime)
            .IsRequired();

        builder.Property(x => x.IsActive)
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .IsRequired();

        builder.HasMany(x => x.Links)
            .WithOne(x => x.Configuration)
            .HasForeignKey(x => x.ConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.IsActive);
        builder.HasIndex(x => x.LastPublishDate);
    }
}

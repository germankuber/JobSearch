using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class ActionFilterConfiguration : IEntityTypeConfiguration<ActionFilter>
{
    public void Configure(EntityTypeBuilder<ActionFilter> builder)
    {
        builder.ToTable("ActionFilters");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ActionType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.FilterType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Enabled)
            .IsRequired();

        builder.Property(x => x.Instructions)
            .HasMaxLength(2000);

        builder.Property(x => x.Threshold)
            .IsRequired();

        // Unique constraint: one filter per action type + filter type combination per configuration
        builder.HasIndex(x => new { x.LinkedInFeedConfigurationId, x.ActionType, x.FilterType })
            .IsUnique();

        builder.HasOne(x => x.LinkedInFeedConfiguration)
            .WithMany(x => x.ActionFilters)
            .HasForeignKey(x => x.LinkedInFeedConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

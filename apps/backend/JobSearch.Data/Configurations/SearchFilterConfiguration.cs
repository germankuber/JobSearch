using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class SearchFilterConfiguration : IEntityTypeConfiguration<SearchFilter>
{
    public void Configure(EntityTypeBuilder<SearchFilter> builder)
    {
        builder.ToTable("SearchFilters");

        builder.HasKey(x => x.Id);

        // Store keywords as JSON arrays
        builder.Property(x => x.IncludeKeywords)
            .HasColumnType("jsonb");

        builder.Property(x => x.ExcludeKeywords)
            .HasColumnType("jsonb");

        builder.Property(x => x.AiFilteringEnabled)
            .IsRequired();

        builder.Property(x => x.AiFilteringInstructions)
            .HasMaxLength(2000);

        builder.Property(x => x.AiFilteringThreshold)
            .IsRequired()
            .HasDefaultValue(70);

        // One-to-one relationship with Configuration
        builder.HasIndex(x => x.ConfigurationId)
            .IsUnique();

        builder.HasOne(x => x.Configuration)
            .WithOne(x => x.SearchFilter)
            .HasForeignKey<SearchFilter>(x => x.ConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

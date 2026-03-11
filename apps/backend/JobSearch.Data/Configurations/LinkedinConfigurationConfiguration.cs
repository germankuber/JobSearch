using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class LinkedinConfigurationConfiguration : IEntityTypeConfiguration<LinkedinConfiguration>
{
    public void Configure(EntityTypeBuilder<LinkedinConfiguration> builder)
    {
        builder.ToTable("LinkedinConfigurations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(x => x.Skill)
            .HasMaxLength(200);

        builder.Property(x => x.Company)
            .HasMaxLength(200);

        builder.Property(x => x.City)
            .HasMaxLength(100);

        builder.Property(x => x.Country)
            .HasMaxLength(100);

        builder.Property(x => x.EasyApply)
            .IsRequired();

        builder.HasIndex(x => x.ConfigurationId)
            .IsUnique();
    }
}

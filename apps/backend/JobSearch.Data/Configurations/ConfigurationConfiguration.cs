using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class ConfigurationConfiguration : IEntityTypeConfiguration<Configuration>
{
    public void Configure(EntityTypeBuilder<Configuration> builder)
    {
        builder.ToTable("Configurations");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Description)
            .HasMaxLength(500);

        builder.HasOne(c => c.Provider)
            .WithMany(p => p.Configurations)
            .HasForeignKey(c => c.ProviderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(c => c.LinkedinConfiguration)
            .WithOne(lc => lc.Configuration)
            .HasForeignKey<LinkedinConfiguration>(lc => lc.ConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

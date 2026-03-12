using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class RemoteYeahConfigurationConfiguration : IEntityTypeConfiguration<RemoteYeahConfiguration>
{
    public void Configure(EntityTypeBuilder<RemoteYeahConfiguration> builder)
    {
        builder.ToTable("RemoteYeahConfigurations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.SearchParams)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasIndex(x => x.ConfigurationId)
            .IsUnique();
    }
}

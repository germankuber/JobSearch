using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class JobApplicationProcessConfiguration : IEntityTypeConfiguration<JobApplicationProcess>
{
    public void Configure(EntityTypeBuilder<JobApplicationProcess> builder)
    {
        builder.ToTable("JobApplicationProcesses");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.HasOne(p => p.Configuration)
            .WithMany(c => c.JobApplicationProcesses)
            .HasForeignKey(p => p.ConfigurationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

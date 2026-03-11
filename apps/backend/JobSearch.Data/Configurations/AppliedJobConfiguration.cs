using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class AppliedJobConfiguration : IEntityTypeConfiguration<AppliedJob>
{
    public void Configure(EntityTypeBuilder<AppliedJob> builder)
    {
        builder.ToTable("AppliedJobs");

        builder.HasKey(aj => aj.Id);

        builder.Property(aj => aj.Url)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(aj => aj.UrlHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(aj => aj.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(aj => aj.Error)
            .HasMaxLength(1000);

        builder.HasOne(aj => aj.JobApplicationProcess)
            .WithMany(p => p.AppliedJobs)
            .HasForeignKey(aj => aj.JobApplicationProcessId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index on UrlHash for fast duplicate checking
        builder.HasIndex(aj => aj.UrlHash);
    }
}

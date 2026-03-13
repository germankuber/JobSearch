using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class FormQuestionConfiguration : IEntityTypeConfiguration<FormQuestion>
{
    public void Configure(EntityTypeBuilder<FormQuestion> builder)
    {
        builder.ToTable("FormQuestions");

        builder.HasKey(fq => fq.Id);

        builder.Property(fq => fq.QuestionText)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(fq => fq.QuestionHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(fq => fq.FieldType)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(fq => fq.Options)
            .HasColumnType("text");

        builder.Property(fq => fq.Answer)
            .HasMaxLength(5000);

        builder.Property(fq => fq.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(fq => fq.Scope)
            .HasConversion<string>()
            .HasMaxLength(20);

        // Relationships
        builder.HasOne(fq => fq.Provider)
            .WithMany()
            .HasForeignKey(fq => fq.ProviderId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(fq => fq.Configuration)
            .WithMany()
            .HasForeignKey(fq => fq.ConfigurationId)
            .OnDelete(DeleteBehavior.SetNull);

        // Unique index: same question hash per provider+configuration scope
        builder.HasIndex(fq => new { fq.QuestionHash, fq.ProviderId, fq.ConfigurationId })
            .IsUnique();
    }
}

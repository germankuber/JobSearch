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
            .HasMaxLength(2000);

        builder.Property(fq => fq.Answer)
            .HasMaxLength(500);

        // Unique index on hash for fast lookup
        builder.HasIndex(fq => fq.QuestionHash).IsUnique();
    }
}

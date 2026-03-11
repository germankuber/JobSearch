using JobSearch.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JobSearch.Data.Configurations;

public class AppliedJobQuestionConfiguration : IEntityTypeConfiguration<AppliedJobQuestion>
{
    public void Configure(EntityTypeBuilder<AppliedJobQuestion> builder)
    {
        builder.ToTable("AppliedJobQuestions");

        builder.HasKey(ajq => ajq.Id);

        builder.Property(ajq => ajq.AnswerGiven)
            .HasMaxLength(500);

        builder.HasOne(ajq => ajq.AppliedJob)
            .WithMany(aj => aj.AppliedJobQuestions)
            .HasForeignKey(ajq => ajq.AppliedJobId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ajq => ajq.FormQuestion)
            .WithMany(fq => fq.AppliedJobQuestions)
            .HasForeignKey(ajq => ajq.FormQuestionId)
            .OnDelete(DeleteBehavior.Cascade);

        // Unique constraint: one question per applied job
        builder.HasIndex(ajq => new { ajq.AppliedJobId, ajq.FormQuestionId }).IsUnique();
    }
}

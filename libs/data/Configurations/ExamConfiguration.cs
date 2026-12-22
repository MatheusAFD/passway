using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.Property(exam => exam.Id).ValueGeneratedNever();
        builder.HasIndex(exam => exam.Slug).IsUnique();
        builder.HasMany(exam => exam.Passages)
            .WithOne()
            .HasForeignKey(passage => passage.ExamId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(exam => exam.Questions)
            .WithOne(question => question.Exam)
            .HasForeignKey(question => question.ExamId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

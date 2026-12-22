using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class MockExamQuestionConfiguration : IEntityTypeConfiguration<MockExamQuestion>
{
    public void Configure(EntityTypeBuilder<MockExamQuestion> builder)
    {
        builder.HasKey(question => new { question.MockExamId, question.Position });
        builder.Property(question => question.Points).HasPointsPrecision();
        builder.HasIndex(question => new { question.MockExamId, question.QuestionId }).IsUnique();
        builder.HasOne(question => question.Question)
            .WithMany()
            .HasForeignKey(question => question.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

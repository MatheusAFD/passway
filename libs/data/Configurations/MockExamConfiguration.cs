using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class MockExamConfiguration : IEntityTypeConfiguration<MockExam>
{
    public void Configure(EntityTypeBuilder<MockExam> builder)
    {
        builder.Property(mockExam => mockExam.Id).ValueGeneratedNever();
        builder.Property(mockExam => mockExam.Kind).HasConversion<string>();
        builder.Property(mockExam => mockExam.WrongAnswerPenalty).HasPointsPrecision();
        builder.HasIndex(mockExam => mockExam.UserId).IsUnique().HasFilter("\"SubmittedAt\" IS NULL");
        builder.HasIndex(mockExam => new { mockExam.UserId, mockExam.StartedAt });
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(mockExam => mockExam.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(mockExam => mockExam.ExamNotice)
            .WithMany()
            .HasForeignKey(mockExam => mockExam.ExamNoticeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(mockExam => mockExam.Questions)
            .WithOne()
            .HasForeignKey(question => question.MockExamId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

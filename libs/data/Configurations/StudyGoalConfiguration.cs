using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class StudyGoalConfiguration : IEntityTypeConfiguration<StudyGoal>
{
    public void Configure(EntityTypeBuilder<StudyGoal> builder)
    {
        builder.HasKey(goal => new { goal.UserId, goal.ExamNoticeId });
        builder.Property(goal => goal.Priority).HasConversion<string>();
        builder.HasOne(goal => goal.User)
            .WithMany()
            .HasForeignKey(goal => goal.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(goal => goal.ExamNotice)
            .WithMany()
            .HasForeignKey(goal => goal.ExamNoticeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

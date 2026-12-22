using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class StudyGoalConfiguration : IEntityTypeConfiguration<StudyGoal>
{
    public void Configure(EntityTypeBuilder<StudyGoal> builder)
    {
        builder.HasKey(goal => goal.UserId);
        builder.HasOne(goal => goal.User)
            .WithOne()
            .HasForeignKey<StudyGoal>(goal => goal.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(goal => goal.ExamNotice)
            .WithMany()
            .HasForeignKey(goal => goal.ExamNoticeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

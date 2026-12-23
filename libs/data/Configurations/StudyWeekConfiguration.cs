using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class StudyWeekConfiguration : IEntityTypeConfiguration<StudyWeek>
{
    public void Configure(EntityTypeBuilder<StudyWeek> builder)
    {
        builder.Property(week => week.Id).ValueGeneratedNever();
        builder.HasIndex(week => new { week.UserId, week.StartsOn }).IsUnique();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(week => week.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<ExamNotice>()
            .WithMany()
            .HasForeignKey(week => week.ExamNoticeId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(week => week.ExamNotices)
            .WithOne()
            .HasForeignKey(planned => planned.StudyWeekId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(week => week.Sessions)
            .WithOne()
            .HasForeignKey(session => session.StudyWeekId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

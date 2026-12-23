using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class StudyWeekExamNoticeConfiguration : IEntityTypeConfiguration<StudyWeekExamNotice>
{
    public void Configure(EntityTypeBuilder<StudyWeekExamNotice> builder)
    {
        builder.HasKey(planned => new { planned.StudyWeekId, planned.ExamNoticeId });
        builder.Property(planned => planned.Priority).HasConversion<string>();
        builder.HasOne(planned => planned.ExamNotice)
            .WithMany()
            .HasForeignKey(planned => planned.ExamNoticeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

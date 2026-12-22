using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class ExamNoticeSubjectConfiguration : IEntityTypeConfiguration<ExamNoticeSubject>
{
    public void Configure(EntityTypeBuilder<ExamNoticeSubject> builder)
    {
        builder.Property(subject => subject.Id).ValueGeneratedNever();
        builder.Property(subject => subject.Weight).HasPointsPrecision();
        builder.HasOne(subject => subject.Subject)
            .WithMany()
            .HasForeignKey(subject => subject.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(subject => subject.Items)
            .WithOne()
            .HasForeignKey(item => item.ExamNoticeSubjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

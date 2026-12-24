using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class ExamNoticeConfiguration : IEntityTypeConfiguration<ExamNotice>
{
    public void Configure(EntityTypeBuilder<ExamNotice> builder)
    {
        builder.Property(examNotice => examNotice.Id).ValueGeneratedNever();
        builder.HasIndex(examNotice => examNotice.Slug).IsUnique();
        builder.HasIndex(examNotice => new { examNotice.OwnerId, examNotice.ReviewId }).IsUnique();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(examNotice => examNotice.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(examNotice => examNotice.WrongAnswerPenalty).HasPointsPrecision();
        builder.Property(examNotice => examNotice.MinimumScore).HasPointsPrecision();
        builder.HasMany(examNotice => examNotice.Parts)
            .WithOne()
            .HasForeignKey(part => part.ExamNoticeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(examNotice => examNotice.Subjects)
            .WithOne()
            .HasForeignKey(subject => subject.ExamNoticeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

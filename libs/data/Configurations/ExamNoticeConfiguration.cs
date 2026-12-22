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
        builder.Property(examNotice => examNotice.WrongAnswerPenalty).HasPrecision(6, 2);
        builder.Property(examNotice => examNotice.MinimumScore).HasPrecision(6, 2);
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

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class ExamNoticePartConfiguration : IEntityTypeConfiguration<ExamNoticePart>
{
    public void Configure(EntityTypeBuilder<ExamNoticePart> builder)
    {
        builder.Property(part => part.Id).ValueGeneratedNever();
        builder.Property(part => part.PointsPerQuestion).HasPointsPrecision();
        builder.Property(part => part.MinimumScore).HasPointsPrecision();
        builder.HasOne(part => part.Exam)
            .WithMany()
            .HasForeignKey(part => part.ExamId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

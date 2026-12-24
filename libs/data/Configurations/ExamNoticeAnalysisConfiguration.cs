using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class ExamNoticeAnalysisConfiguration : IEntityTypeConfiguration<ExamNoticeAnalysis>
{
    public void Configure(EntityTypeBuilder<ExamNoticeAnalysis> builder)
    {
        builder.Property(analysis => analysis.Id).ValueGeneratedNever();
        builder.HasIndex(analysis => new { analysis.UserId, analysis.StartedAt });
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(analysis => analysis.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class StudySessionConfiguration : IEntityTypeConfiguration<StudySession>
{
    public void Configure(EntityTypeBuilder<StudySession> builder)
    {
        builder.Property(session => session.Id).ValueGeneratedNever();
        builder.Property(session => session.Kind).HasConversion<string>();
        builder.HasIndex(session => new { session.StudyWeekId, session.IdempotencyKey }).IsUnique();
        builder.HasOne(session => session.Topic)
            .WithMany()
            .HasForeignKey(session => session.TopicId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(session => session.Questions)
            .WithOne()
            .HasForeignKey(question => question.StudySessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

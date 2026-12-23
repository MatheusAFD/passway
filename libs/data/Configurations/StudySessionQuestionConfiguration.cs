using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class StudySessionQuestionConfiguration : IEntityTypeConfiguration<StudySessionQuestion>
{
    public void Configure(EntityTypeBuilder<StudySessionQuestion> builder)
    {
        builder.HasKey(question => new { question.StudySessionId, question.Position });
        builder.HasIndex(question => new { question.StudySessionId, question.QuestionId }).IsUnique();
        builder.HasOne(question => question.Question)
            .WithMany()
            .HasForeignKey(question => question.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

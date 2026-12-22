using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.Property(question => question.Id).ValueGeneratedNever();
        builder.Property(question => question.Type).HasConversion<string>();
        builder.HasIndex(question => new { question.ExamId, question.Number }).IsUnique();
        builder.HasOne(question => question.Passage)
            .WithMany()
            .HasForeignKey(question => question.PassageId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(question => question.Topic)
            .WithMany()
            .HasForeignKey(question => question.TopicId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(question => question.Options)
            .WithOne()
            .HasForeignKey(option => option.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(question => question.Answers)
            .WithOne()
            .HasForeignKey(answer => answer.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

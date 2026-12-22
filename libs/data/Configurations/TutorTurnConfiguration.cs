using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class TutorTurnConfiguration : IEntityTypeConfiguration<TutorTurn>
{
    public void Configure(EntityTypeBuilder<TutorTurn> builder)
    {
        builder.Property(turn => turn.Id).ValueGeneratedNever();
        builder.HasIndex(turn => new { turn.UserId, turn.AskedAt });
        builder.HasIndex(turn => new { turn.UserId, turn.QuestionId, turn.AskedAt });
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(turn => turn.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Question>()
            .WithMany()
            .HasForeignKey(turn => turn.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

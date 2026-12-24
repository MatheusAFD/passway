using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class ExamNoticeDraftConfiguration : IEntityTypeConfiguration<ExamNoticeDraft>
{
    public void Configure(EntityTypeBuilder<ExamNoticeDraft> builder)
    {
        builder.Property(draft => draft.Id).ValueGeneratedNever();
        builder.Property(draft => draft.Review).HasColumnType("jsonb");
        builder.HasIndex(draft => draft.UserId).IsUnique();
        builder.HasIndex(draft => draft.CreatedAt);
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(draft => draft.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

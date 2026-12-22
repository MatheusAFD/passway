using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class StudyRestrictionConfiguration : IEntityTypeConfiguration<StudyRestriction>
{
    public void Configure(EntityTypeBuilder<StudyRestriction> builder)
    {
        builder.Property(restriction => restriction.Id).ValueGeneratedNever();
        builder.Property(restriction => restriction.DayOfWeek).HasConversion<string>();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(restriction => restriction.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

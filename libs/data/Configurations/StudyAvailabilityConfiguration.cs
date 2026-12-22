using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class StudyAvailabilityConfiguration : IEntityTypeConfiguration<StudyAvailability>
{
    public void Configure(EntityTypeBuilder<StudyAvailability> builder)
    {
        builder.Property(availability => availability.Id).ValueGeneratedNever();
        builder.Property(availability => availability.DayOfWeek).HasConversion<string>();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(availability => availability.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class RadarContestConfiguration : IEntityTypeConfiguration<RadarContest>
{
    public void Configure(EntityTypeBuilder<RadarContest> builder)
    {
        builder.Property(contest => contest.Id).ValueGeneratedNever();
        builder.Property(contest => contest.SearchedRegion).HasConversion<string>();
        builder.Property(contest => contest.SearchedArea).HasConversion<string>();
        builder.Property(contest => contest.Region).HasConversion<string>();
        builder.Property(contest => contest.Status).HasConversion<string>();
        builder.Property(contest => contest.Decision).HasConversion<string>();
        builder.HasIndex(contest => new { contest.UserId, contest.SearchedRegion, contest.SearchedArea });
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(contest => contest.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

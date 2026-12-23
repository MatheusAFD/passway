using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class RadarSearchConfiguration : IEntityTypeConfiguration<RadarSearch>
{
    public void Configure(EntityTypeBuilder<RadarSearch> builder)
    {
        builder.Property(search => search.Id).ValueGeneratedNever();
        builder.Property(search => search.Region).HasConversion<string>();
        builder.Property(search => search.Area).HasConversion<string>();
        builder.HasIndex(search => new { search.UserId, search.StartedAt });
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(search => search.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

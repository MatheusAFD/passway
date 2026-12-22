using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rumo.Data.Entities;

namespace Rumo.Data.Configurations;

internal sealed class EditalConfiguration : IEntityTypeConfiguration<Edital>
{
    public void Configure(EntityTypeBuilder<Edital> builder)
    {
        builder.Property(edital => edital.Id).ValueGeneratedNever();
        builder.HasIndex(edital => edital.Slug).IsUnique();
        builder.HasMany(edital => edital.Subjects)
            .WithOne()
            .HasForeignKey(subject => subject.EditalId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

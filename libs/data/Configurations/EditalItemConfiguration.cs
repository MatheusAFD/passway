using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rumo.Data.Entities;

namespace Rumo.Data.Configurations;

internal sealed class EditalItemConfiguration : IEntityTypeConfiguration<EditalItem>
{
    public void Configure(EntityTypeBuilder<EditalItem> builder)
    {
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.HasMany(item => item.Topics).WithMany();
    }
}

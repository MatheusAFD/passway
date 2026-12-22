using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rumo.Data.Entities;

namespace Rumo.Data.Configurations;

internal sealed class LoginLinkConfiguration : IEntityTypeConfiguration<LoginLink>
{
    public void Configure(EntityTypeBuilder<LoginLink> builder)
    {
        builder.Property(link => link.Id).ValueGeneratedNever();
        builder.Property(link => link.Email).HasMaxLength(254);
        builder.HasIndex(link => link.TokenHash).IsUnique();
        builder.HasIndex(link => link.Email);
    }
}

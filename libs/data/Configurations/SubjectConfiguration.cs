using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> builder)
    {
        builder.Property(subject => subject.Id).ValueGeneratedNever();
        builder.HasIndex(subject => subject.Slug).IsUnique();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(subject => subject.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

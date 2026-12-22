using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rumo.Data.Entities;

namespace Rumo.Data.Configurations;

internal sealed class EditalSubjectConfiguration : IEntityTypeConfiguration<EditalSubject>
{
    public void Configure(EntityTypeBuilder<EditalSubject> builder)
    {
        builder.Property(subject => subject.Id).ValueGeneratedNever();
        builder.Property(subject => subject.Weight).HasPrecision(6, 2);
        builder.HasOne(subject => subject.Subject)
            .WithMany()
            .HasForeignKey(subject => subject.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(subject => subject.Items)
            .WithOne()
            .HasForeignKey(item => item.EditalSubjectId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

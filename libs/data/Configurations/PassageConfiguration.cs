using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Rumo.Data.Entities;

namespace Rumo.Data.Configurations;

internal sealed class PassageConfiguration : IEntityTypeConfiguration<Passage>
{
    public void Configure(EntityTypeBuilder<Passage> builder)
    {
        builder.Property(passage => passage.Id).ValueGeneratedNever();
        builder.HasIndex(passage => new { passage.ExamId, passage.Key }).IsUnique();
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class ExamNoticeItemConfiguration : IEntityTypeConfiguration<ExamNoticeItem>
{
    public void Configure(EntityTypeBuilder<ExamNoticeItem> builder)
    {
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.HasMany(item => item.Topics).WithMany();
    }
}

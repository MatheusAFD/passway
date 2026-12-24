using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class TopicConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.Property(topic => topic.Id).ValueGeneratedNever();
        builder.HasIndex(topic => topic.Slug).IsUnique();
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(topic => topic.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(topic => topic.Subject)
            .WithMany()
            .HasForeignKey(topic => topic.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

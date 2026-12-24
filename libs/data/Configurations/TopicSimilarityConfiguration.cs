using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Passway.Data.Entities;

namespace Passway.Data.Configurations;

internal sealed class TopicSimilarityConfiguration : IEntityTypeConfiguration<TopicSimilarity>
{
    public void Configure(EntityTypeBuilder<TopicSimilarity> builder)
    {
        builder.HasKey(similarity => new { similarity.TopicId, similarity.KnownTopicId });
        builder.HasOne(similarity => similarity.Topic)
            .WithMany()
            .HasForeignKey(similarity => similarity.TopicId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(similarity => similarity.KnownTopic)
            .WithMany()
            .HasForeignKey(similarity => similarity.KnownTopicId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

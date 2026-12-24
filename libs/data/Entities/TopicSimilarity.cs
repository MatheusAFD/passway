namespace Passway.Data.Entities;

public sealed class TopicSimilarity
{
    public Guid TopicId { get; init; }

    public required Topic Topic { get; init; }

    public Guid KnownTopicId { get; init; }

    public required Topic KnownTopic { get; init; }

    public required string Difference { get; init; }
}

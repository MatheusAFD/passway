namespace Passway.Data.Entities;

public sealed class Topic
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid SubjectId { get; init; }

    public required Subject Subject { get; set; }

    public required string Slug { get; init; }

    public required string Name { get; set; }
}

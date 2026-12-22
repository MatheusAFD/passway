namespace Rumo.Data.Entities;

public sealed class EditalItem
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid EditalSubjectId { get; init; }

    public required int Position { get; init; }

    public required string Text { get; init; }

    public ICollection<Topic> Topics { get; init; } = [];
}

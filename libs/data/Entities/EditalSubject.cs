namespace Rumo.Data.Entities;

public sealed class EditalSubject
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid EditalId { get; init; }

    public Guid SubjectId { get; init; }

    public required Subject Subject { get; init; }

    public required string Name { get; init; }

    public required int Position { get; init; }

    public required decimal Weight { get; init; }

    public required int QuestionCount { get; init; }

    public ICollection<EditalItem> Items { get; init; } = [];
}

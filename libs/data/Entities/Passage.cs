namespace Passway.Data.Entities;

public sealed class Passage
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid ExamId { get; init; }

    public required string Key { get; init; }

    public required string Text { get; set; }
}

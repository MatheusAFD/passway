namespace Passway.Data.Entities;

public sealed class ExamNoticeDraft
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required IReadOnlyList<string> Pages { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public string? Review { get; set; }
}

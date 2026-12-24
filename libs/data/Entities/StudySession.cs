namespace Passway.Data.Entities;

public sealed class StudySession
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid StudyWeekId { get; init; }

    public required DateOnly Date { get; init; }

    public required TimeOnly StartsAt { get; init; }

    public required TimeOnly EndsAt { get; init; }

    public required StudySessionKind Kind { get; init; }

    public Guid? TopicId { get; init; }

    public Topic? Topic { get; init; }

    public bool IsExtra { get; init; }

    public Guid? IdempotencyKey { get; init; }

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public DateTimeOffset? ReopenedAt { get; set; }

    public ICollection<StudySessionQuestion> Questions { get; init; } = [];
}

namespace Passway.Data.Entities;

public sealed class StudyRestriction
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public DayOfWeek? DayOfWeek { get; init; }

    public DateOnly? Date { get; init; }

    public TimeOnly? StartsAt { get; init; }

    public TimeOnly? EndsAt { get; init; }
}

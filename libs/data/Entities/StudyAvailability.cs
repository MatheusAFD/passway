namespace Passway.Data.Entities;

public sealed class StudyAvailability
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required DayOfWeek DayOfWeek { get; init; }

    public required TimeOnly StartsAt { get; init; }

    public required TimeOnly EndsAt { get; init; }
}

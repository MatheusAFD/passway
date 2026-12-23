namespace Passway.Data.Entities;

public sealed class StudySessionQuestion
{
    public Guid StudySessionId { get; init; }

    public required int Position { get; init; }

    public required Guid QuestionId { get; init; }

    public Question Question { get; init; } = null!;
}

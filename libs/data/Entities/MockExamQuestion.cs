namespace Passway.Data.Entities;

public sealed class MockExamQuestion
{
    public Guid MockExamId { get; init; }

    public required int Position { get; init; }

    public required Guid QuestionId { get; init; }

    public Question Question { get; init; } = null!;

    public required decimal Points { get; init; }

    public string? Choice { get; set; }

    public DateTimeOffset? ChosenAt { get; set; }
}

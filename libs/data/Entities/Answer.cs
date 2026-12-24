namespace Passway.Data.Entities;

public sealed class Answer
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required Guid QuestionId { get; init; }

    public required string Choice { get; init; }

    public required DateTimeOffset AnsweredAt { get; init; }

    public Guid? IdempotencyKey { get; init; }
}

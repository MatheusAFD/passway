namespace Passway.Data.Entities;

public sealed class TutorTurn
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required Guid QuestionId { get; init; }

    public required string Message { get; init; }

    public string? Reply { get; set; }

    public required DateTimeOffset AskedAt { get; init; }

    public string? Model { get; set; }

    public long? InputTokens { get; set; }

    public long? OutputTokens { get; set; }
}

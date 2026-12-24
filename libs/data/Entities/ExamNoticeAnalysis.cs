namespace Passway.Data.Entities;

public sealed class ExamNoticeAnalysis
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required DateTimeOffset StartedAt { get; init; }
}

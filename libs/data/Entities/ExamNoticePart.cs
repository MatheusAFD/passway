namespace Passway.Data.Entities;

public sealed class ExamNoticePart
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid ExamNoticeId { get; init; }

    public required int Position { get; init; }

    public required string Name { get; init; }

    public Guid ExamId { get; init; }

    public required Exam Exam { get; init; }

    public required decimal PointsPerQuestion { get; init; }

    public decimal? MinimumScore { get; init; }
}

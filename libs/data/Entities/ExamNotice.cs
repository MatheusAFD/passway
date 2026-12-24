namespace Passway.Data.Entities;

public sealed class ExamNotice : IOwned
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid? OwnerId { get; init; }

    public Guid? ReviewId { get; init; }

    public required string Slug { get; init; }

    public required string Name { get; set; }

    public required string Organization { get; set; }

    public required string Board { get; set; }

    public required int Year { get; set; }

    public DateOnly? ExamDate { get; set; }

    public required int ExamDurationMinutes { get; set; }

    public int? OfficialExamDurationMinutes { get; set; }

    public required decimal WrongAnswerPenalty { get; set; }

    public decimal? MinimumScore { get; set; }

    public DateTimeOffset? RemovedAt { get; set; }

    public ICollection<ExamNoticeSubject> Subjects { get; init; } = [];

    public ICollection<ExamNoticePart> Parts { get; init; } = [];
}

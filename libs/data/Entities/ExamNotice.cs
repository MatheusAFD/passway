namespace Passway.Data.Entities;

public sealed class ExamNotice
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Slug { get; init; }

    public required string Name { get; set; }

    public required string Organization { get; set; }

    public required string Board { get; set; }

    public required int Year { get; set; }

    public DateOnly? ExamDate { get; set; }

    public required int ExamDurationMinutes { get; set; }

    /// <summary>Set when the real exam lasted longer, because it also had an essay.</summary>
    public int? OfficialExamDurationMinutes { get; set; }

    public required decimal WrongAnswerPenalty { get; set; }

    public decimal? MinimumScore { get; set; }

    public ICollection<ExamNoticeSubject> Subjects { get; init; } = [];

    public ICollection<ExamNoticePart> Parts { get; init; } = [];
}

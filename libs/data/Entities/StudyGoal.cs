namespace Passway.Data.Entities;

public sealed class StudyGoal
{
    public Guid UserId { get; init; }

    public required User User { get; init; }

    public Guid ExamNoticeId { get; set; }

    public required ExamNotice ExamNotice { get; set; }

    public DateOnly? ExamDate { get; set; }

    public required DateTimeOffset UpdatedAt { get; set; }
}

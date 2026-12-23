using Passway.Domain.StudyPlans;

namespace Passway.Data.Entities;

public sealed class StudyGoal
{
    public Guid UserId { get; init; }

    public required User User { get; init; }

    public Guid ExamNoticeId { get; init; }

    public required ExamNotice ExamNotice { get; init; }

    public DateOnly? ExamDate { get; set; }

    public StudyPriority Priority { get; set; }

    public required DateTimeOffset UpdatedAt { get; set; }
}

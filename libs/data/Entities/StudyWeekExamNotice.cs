using Passway.Domain.StudyPlans;

namespace Passway.Data.Entities;

public sealed class StudyWeekExamNotice
{
    public Guid StudyWeekId { get; init; }

    public required Guid ExamNoticeId { get; init; }

    public ExamNotice? ExamNotice { get; init; }

    public required DateOnly? ExamDate { get; init; }

    public required StudyPriority Priority { get; init; }
}

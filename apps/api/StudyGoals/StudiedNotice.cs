using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyGoals;

internal sealed record StudiedNotice(
    Guid Id,
    string Slug,
    string Name,
    DateOnly? ExamDate,
    bool HasOwnExamDate,
    bool HasExamPassed,
    StudyPriority Priority)
{
    public DateOnly? UpcomingExamDate => HasExamPassed ? null : ExamDate;
}

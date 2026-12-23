namespace Passway.Domain.StudyPlans;

public sealed record ExamDemand(DateOnly? ExamDate, decimal Share, StudyPriority Priority)
{
    private decimal Level => Priority == StudyPriority.High ? StudyGoalRules.HighLevel : StudyGoalRules.NormalLevel;

    public bool HasExamAfter(DateOnly date) => ExamDate is null || ExamDate > date;

    public decimal GetWeight(DateOnly date) => HasExamAfter(date) ? Share * Level * GetUrgency(date) : 0m;

    private decimal GetUrgency(DateOnly date) =>
        ExamDate is { } examDate
            ? Math.Clamp(
                StudyGoalRules.DaysLeftAtLowestUrgency / (examDate.DayNumber - date.DayNumber),
                StudyGoalRules.LowestUrgency,
                StudyGoalRules.HighestUrgency)
            : StudyGoalRules.LowestUrgency;
}

namespace Passway.Domain.StudyPlans;

public sealed record PlanTopic(
    Guid Id,
    Guid SubjectId,
    IReadOnlyList<ExamDemand> Demands,
    int Answered,
    int Correct,
    int SessionCount)
{
    private const int TieDecimals = 12;

    private decimal Mastery => (Correct + 1m) / (Answered + 2m);

    public bool HasExamAfter(DateOnly date) => Demands.Any(demand => demand.HasExamAfter(date));

    public bool HasDatedExamAfter(DateOnly date) => Demands.Any(demand => demand.ExamDate > date);

    public decimal GetPriority(DateOnly date) => Math.Round(
        Demands.Sum(demand => demand.GetWeight(date)) * (1 - Mastery) / (SessionCount + 1),
        TieDecimals);
}

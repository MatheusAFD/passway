namespace Passway.Domain.StudyPlans;

public sealed record PlanTopic(Guid Id, Guid SubjectId, decimal Share, int Answered, int Correct, int SessionCount)
{
    // Starts at 50% and moves slowly, so that one lucky answer does not hide a topic.
    private decimal Mastery => (Correct + 1m) / (Answered + 2m);

    public decimal Priority => Share * (1 - Mastery) / (SessionCount + 1);
}

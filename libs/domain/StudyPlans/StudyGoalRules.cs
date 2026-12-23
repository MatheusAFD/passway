namespace Passway.Domain.StudyPlans;

public static class StudyGoalRules
{
    public const int MaxGoals = 3;

    public const decimal NormalLevel = 1m;

    public const decimal HighLevel = 2m;

    public const decimal LowestUrgency = 1m;

    public const decimal HighestUrgency = 3m;

    public const decimal DaysLeftAtLowestUrgency = 90m;
}

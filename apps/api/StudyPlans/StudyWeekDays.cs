namespace Passway.Api.StudyPlans;

internal static class StudyWeekDays
{
    public const int DaysPerWeek = 7;

    public static DateOnly GetMonday(this DateOnly date) => date.AddDays(-date.DayOfWeek.CountDaysSinceMonday());

    public static int CountDaysSinceMonday(this DayOfWeek day) => ((int)day + DaysPerWeek - 1) % DaysPerWeek;
}

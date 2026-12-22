namespace Passway.Domain.StudyPlans;

public sealed record AvailableTime(DayOfWeek DayOfWeek, TimeOnly Start, TimeOnly End);

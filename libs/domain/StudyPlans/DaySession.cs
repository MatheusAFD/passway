namespace Passway.Domain.StudyPlans;

public sealed record DaySession(Guid Id, StudySlot Slot, DateTime? StartedAt, bool IsExtra, bool IsCompleted);

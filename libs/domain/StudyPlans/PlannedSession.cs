namespace Passway.Domain.StudyPlans;

public sealed record PlannedSession(StudySlot Slot, Guid? TopicId);

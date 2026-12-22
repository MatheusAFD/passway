namespace Passway.Domain.StudyPlans;

public sealed record ExistingSession(StudySlot Slot, Guid? TopicId, bool IsCompleted);

namespace Passway.Domain.StudyPlans;

/// <summary>A session without a topic is a review.</summary>
public sealed record PlannedSession(StudySlot Slot, Guid? TopicId);

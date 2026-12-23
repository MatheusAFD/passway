namespace Passway.Domain.StudyPlans;

public sealed record TopicSupply(SessionTopic Topic, int Available, int Wrong);

namespace Passway.Domain.StudyPlans;

public sealed record SubjectTopics(decimal Share, IReadOnlyList<Guid> TopicIds);

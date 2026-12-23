namespace Passway.Api.StudyPlans;

internal sealed record ServedNotice(string Slug, string Name, DateOnly? ExamDate, List<Guid> TopicIds)
{
    public bool IsServedBy(DateOnly date, Guid? topicId) =>
        !(ExamDate < date) && (topicId is not { } id || TopicIds.Contains(id));
}

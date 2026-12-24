using Microsoft.EntityFrameworkCore;
using Passway.Api.StudyPlans;
using Passway.Data;
using Passway.Domain;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyGoals;

internal sealed class StudyGoalProgressService(AppDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyList<StudyGoalProgressResponse>> GetProgressAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var studied = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        var subjectsByNotice = await GetSubjectsAsync(studied.GetIds(), cancellationToken);
        var completedCounts = await db.CountCompletedSessionsAsync(userId, cancellationToken);
        var studiedTopicIds = completedCounts.Keys.ToHashSet();
        var slugsByTopic = studied
            .SelectMany(
                notice => subjectsByNotice[notice.Id].SelectMany(subject => subject.Topics).DistinctBy(topic => topic.Id),
                (notice, topic) => (TopicId: topic.Id, notice.Slug))
            .ToLookup(asked => asked.TopicId, asked => asked.Slug);

        return
        [
            .. studied.Select(notice => Describe(
                notice,
                subjectsByNotice[notice.Id],
                studiedTopicIds,
                slugsByTopic)),
        ];
    }

    public async Task<StudyGoalImpactResponse?> GetImpactAsync(
        Guid userId,
        string slug,
        CancellationToken cancellationToken)
    {
        var noticeId = await db.ExamNotices
            .VisibleTo(userId)
            .Where(notice => notice.Slug == slug)
            .Select(notice => (Guid?)notice.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (noticeId is not { } id)
        {
            return null;
        }

        var studied = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        var otherIds = studied
            .Where(notice => !notice.HasExamPassed && notice.Id != id)
            .Select(notice => notice.Id)
            .ToList();
        var topics = GetTopicIds([id]);
        var sharedTopicIds = GetTopicIds(otherIds);
        var total = await topics.CountAsync(cancellationToken);
        var shared = await topics.CountAsync(topicId => sharedTopicIds.Contains(topicId), cancellationToken);

        return new StudyGoalImpactResponse(total - shared, shared);
    }

    private static StudyGoalProgressResponse Describe(
        StudiedNotice notice,
        List<NoticeSubject> subjects,
        HashSet<Guid> studiedTopicIds,
        ILookup<Guid, string> slugsByTopic)
    {
        var shares = ExamShare.Calculate(
            [.. subjects.Select(subject => new SubjectWeight(subject.Weight, subject.QuestionCount))]);
        List<SubjectTopics> subjectTopics =
        [
            .. subjects.Zip(shares, (subject, share) =>
                new SubjectTopics(share, [.. subject.Topics.Select(topic => topic.Id)])),
        ];

        return new StudyGoalProgressResponse(
            notice.Slug,
            notice.Name,
            StudiedShare.Calculate(subjectTopics, studiedTopicIds),
            [
                .. subjects.Zip(shares, (subject, share) => new StudyGoalSubjectResponse(
                    subject.Name,
                    subject.QuestionCount,
                    subject.Weight,
                    share,
                    [
                        .. subject.Topics.Select(topic => new StudyGoalTopicResponse(
                            topic.Slug,
                            topic.Name,
                            studiedTopicIds.Contains(topic.Id),
                            [.. slugsByTopic[topic.Id].Where(slug => slug != notice.Slug)])),
                    ])),
            ]);
    }

    private async Task<Dictionary<Guid, List<NoticeSubject>>> GetSubjectsAsync(
        IReadOnlyList<Guid> noticeIds,
        CancellationToken cancellationToken)
    {
        var notices = await db.ExamNotices
            .AsNoTracking()
            .AsSplitQuery()
            .Include(notice => notice.Subjects.OrderBy(subject => subject.Position))
            .ThenInclude(subject => subject.Items.OrderBy(item => item.Position))
            .ThenInclude(item => item.Topics.OrderBy(topic => topic.Name))
            .Where(notice => noticeIds.Contains(notice.Id))
            .ToListAsync(cancellationToken);

        return notices.ToDictionary(notice => notice.Id, notice => notice.Subjects
            .Select(subject => new NoticeSubject(
                subject.Name,
                subject.QuestionCount,
                subject.Weight,
                [
                    .. subject.Items
                        .SelectMany(item => item.Topics)
                        .DistinctBy(topic => topic.Id)
                        .Select(topic => new SubjectTopic(topic.Id, topic.Slug, topic.Name)),
                ]))
            .ToList());
    }

    private IQueryable<Guid> GetTopicIds(IReadOnlyList<Guid> noticeIds) =>
        db.ExamNotices
            .Where(notice => noticeIds.Contains(notice.Id))
            .SelectMany(notice => notice.Subjects)
            .SelectMany(subject => subject.Items)
            .SelectMany(item => item.Topics)
            .Select(topic => topic.Id)
            .Distinct();

    private sealed record NoticeSubject(
        string Name,
        int QuestionCount,
        decimal Weight,
        IReadOnlyList<SubjectTopic> Topics);

    private sealed record SubjectTopic(Guid Id, string Slug, string Name);
}

using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Passway.Api.StudyPlans;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Practice;

internal static class PracticeQueries
{
    public static readonly Expression<Func<Question, PracticeQuestionResponse>> ToResponse = question =>
        new PracticeQuestionResponse(
            question.Id,
            question.Exam.Board,
            question.Exam.Organization,
            question.Exam.Position,
            question.Exam.Year,
            question.Number,
            question.Exam.SourceUrl,
            question.Topic.Subject.Name,
            question.Topic.Name,
            question.Type,
            question.Passage == null ? null : question.Passage.Text,
            question.Command,
            question.Statement,
            question.Options
                .OrderBy(option => option.Letter)
                .Select(option => new PracticeOptionResponse(option.Letter, option.Text))
                .ToList());

    public static IQueryable<Question> AvailableQuestions(AppDbContext db, IReadOnlyList<Guid> examNoticeIds)
    {
        var topicIds = GetTopicIds(db, examNoticeIds);
        return UsableQuestions(db).Where(question => topicIds.Contains(question.TopicId));
    }

    public static IQueryable<Question> AnswerableQuestions(
        AppDbContext db,
        IReadOnlyList<Guid> examNoticeIds,
        Guid userId)
    {
        var topicIds = GetTopicIds(db, examNoticeIds);
        var sessionQuestionIds = db.GetSessionsOf(userId)
            .SelectMany(session => session.Questions)
            .Select(chosen => chosen.QuestionId);
        return UsableQuestions(db).Where(question =>
            topicIds.Contains(question.TopicId) || sessionQuestionIds.Contains(question.Id));
    }

    public static IQueryable<Question> OrderByNewestExam(this IQueryable<Question> questions) =>
        questions
            .OrderByDescending(question => question.Exam.Year)
            .ThenBy(question => question.Exam.Slug)
            .ThenBy(question => question.Number);

    public static IQueryable<Question> After(this IQueryable<Question> questions, QuestionCursor cursor) =>
#pragma warning disable CA1309 // Runs in the database, and EF Core only translates this overload.
        questions.Where(question =>
            question.Exam.Year < cursor.Year
            || (question.Exam.Year == cursor.Year
                && (string.Compare(question.Exam.Slug, cursor.ExamSlug) > 0
                    || (question.Exam.Slug == cursor.ExamSlug && question.Number > cursor.Number))));
#pragma warning restore CA1309

    public static IQueryable<Attempt> WithLastChoice(this IQueryable<Question> questions, Guid userId) =>
        questions.Select(question => new Attempt
        {
            Question = question,
            LastChoice = question.Answers
                .Where(answer => answer.UserId == userId)
                .OrderByDescending(answer => answer.AnsweredAt)
                .ThenByDescending(answer => answer.Id)
                .Select(answer => answer.Choice)
                .FirstOrDefault(),
        });

    public static Task<Dictionary<Guid, TopicTotal>> GetTopicTotalsAsync(
        AppDbContext db,
        IReadOnlyList<Guid> examNoticeIds,
        Guid userId,
        CancellationToken cancellationToken) =>
        AvailableQuestions(db, examNoticeIds)
            .WithLastChoice(userId)
            .GroupBy(attempt => new { attempt.Question.TopicId, attempt.Question.Topic.SubjectId })
            .Select(group => new TopicTotal(
                group.Key.TopicId,
                group.Key.SubjectId,
                group.Count(),
                group.Count(attempt => attempt.LastChoice != null),
                group.Count(attempt => attempt.LastChoice == attempt.Question.CorrectChoice)))
            .ToDictionaryAsync(total => total.TopicId, cancellationToken);

    public static async Task<IReadOnlyList<SubjectProgressResponse>> GetProgressAsync(
        AppDbContext db,
        IReadOnlyList<Guid> examNoticeIds,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var totals = await GetTopicTotalsAsync(db, examNoticeIds, userId, cancellationToken);

        var topics = await db.ExamNotices
            .Where(notice => examNoticeIds.Contains(notice.Id))
            .SelectMany(notice => notice.Subjects, (notice, subject) => new { NoticeSlug = notice.Slug, Subject = subject })
            .SelectMany(
                noticeSubject => noticeSubject.Subject.Items,
                (noticeSubject, item) => new
                {
                    noticeSubject.NoticeSlug,
                    noticeSubject.Subject.ExamNoticeId,
                    SubjectPosition = noticeSubject.Subject.Position,
                    Item = item,
                })
            .SelectMany(subjectItem => subjectItem.Item.Topics, (subjectItem, topic) => new
            {
                subjectItem.NoticeSlug,
                subjectItem.ExamNoticeId,
                subjectItem.SubjectPosition,
                ItemPosition = subjectItem.Item.Position,
                topic.Id,
                topic.Slug,
                topic.Name,
                SubjectSlug = topic.Subject.Slug,
                SubjectName = topic.Subject.Name,
            })
            .OrderBy(topic => topic.SubjectPosition)
            .ThenBy(topic => topic.ItemPosition)
            .ThenBy(topic => topic.Name)
            .ToListAsync(cancellationToken);
        var topicsByNotice = topics.ToLookup(topic => topic.ExamNoticeId);
        var noticeSlugs = examNoticeIds
            .SelectMany(examNoticeId => topicsByNotice[examNoticeId])
            .ToLookup(topic => topic.Id, topic => topic.NoticeSlug);

        return
        [
            .. examNoticeIds
                .SelectMany(examNoticeId => topicsByNotice[examNoticeId])
                .DistinctBy(topic => topic.Id)
                .GroupBy(topic => new { topic.SubjectSlug, topic.SubjectName })
                .Select(group =>
                {
                    List<TopicProgressResponse> topicProgress =
                    [
                        .. group.Select(topic =>
                        {
                            var total = totals.GetValueOrDefault(topic.Id);
                            return new TopicProgressResponse(
                                topic.Slug,
                                topic.Name,
                                total?.Available ?? 0,
                                total?.Answered ?? 0,
                                total?.Correct ?? 0,
                                [.. noticeSlugs[topic.Id].Distinct()]);
                        }),
                    ];
                    return new SubjectProgressResponse(
                        group.Key.SubjectSlug,
                        group.Key.SubjectName,
                        topicProgress.Sum(topic => topic.Available),
                        topicProgress.Sum(topic => topic.Answered),
                        topicProgress.Sum(topic => topic.Correct),
                        topicProgress);
                }),
        ];
    }

    private static IQueryable<Question> UsableQuestions(AppDbContext db) =>
        db.Questions
            .AsNoTracking()
            .Where(question => !question.IsVoided && question.UnusableReason == null);

    private static IQueryable<Guid> GetTopicIds(AppDbContext db, IReadOnlyList<Guid> examNoticeIds) =>
        db.ExamNotices
            .Where(notice => examNoticeIds.Contains(notice.Id))
            .SelectMany(notice => notice.Subjects)
            .SelectMany(subject => subject.Items)
            .SelectMany(item => item.Topics)
            .Select(topic => topic.Id);

    public sealed record QuestionCursor(int Year, string ExamSlug, int Number);

    public sealed record TopicTotal(Guid TopicId, Guid SubjectId, int Available, int Answered, int Correct)
    {
        public int Wrong => Answered - Correct;
    }

    public sealed class Attempt
    {
        public required Question Question { get; init; }

        public string? LastChoice { get; init; }
    }
}

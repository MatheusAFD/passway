using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Practice;

internal static class PracticeQueries
{
    public static IQueryable<Question> AvailableQuestions(AppDbContext db, Guid examNoticeId)
    {
        var topicIds = db.ExamNotices
            .Where(notice => notice.Id == examNoticeId)
            .SelectMany(notice => notice.Subjects)
            .SelectMany(subject => subject.Items)
            .SelectMany(item => item.Topics)
            .Select(topic => topic.Id);

        return db.Questions
            .AsNoTracking()
            .Where(question => !question.IsVoided
                && question.UnusableReason == null
                && topicIds.Contains(question.TopicId));
    }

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
        Guid examNoticeId,
        Guid userId,
        CancellationToken cancellationToken) =>
        AvailableQuestions(db, examNoticeId)
            .WithLastChoice(userId)
            .GroupBy(attempt => attempt.Question.TopicId)
            .Select(group => new TopicTotal(
                group.Key,
                group.Count(),
                group.Count(attempt => attempt.LastChoice != null),
                group.Count(attempt => attempt.LastChoice == attempt.Question.CorrectChoice)))
            .ToDictionaryAsync(total => total.TopicId, cancellationToken);

    public sealed record TopicTotal(Guid TopicId, int Available, int Answered, int Correct);

    public sealed class Attempt
    {
        public required Question Question { get; init; }

        public string? LastChoice { get; init; }
    }
}

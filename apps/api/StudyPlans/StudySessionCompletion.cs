using Microsoft.EntityFrameworkCore;
using Passway.Data;

namespace Passway.Api.StudyPlans;

internal static class StudySessionCompletion
{
    public static Task CompleteAnsweredSessionsAsync(
        this AppDbContext db,
        Guid userId,
        IReadOnlyList<Guid> answeredQuestionIds,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        db.GetSessionsOf(userId)
            .Where(session => session.StartedAt != null
                && session.CompletedAt == null
                && session.ReopenedAt == null)
            .Where(session => session.Questions.Any(chosen => answeredQuestionIds.Contains(chosen.QuestionId)))
            .Where(session => session.Questions.All(chosen =>
                chosen.Question.IsVoided
                || chosen.Question.UnusableReason != null
                || chosen.Question.Answers.Any(answer =>
                    answer.UserId == userId && answer.AnsweredAt > session.StartedAt)))
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(session => session.CompletedAt, (DateTimeOffset?)now),
                cancellationToken);
}

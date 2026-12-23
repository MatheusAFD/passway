using Microsoft.EntityFrameworkCore;
using Passway.Api.Practice;
using Passway.Api.StudyGoals;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Tutor;

internal sealed class TutorService(AppDbContext db, TutorTurnRunner runner, TimeProvider clock)
{
    public Task<IReadOnlyList<TutorTurnResponse>> GetTurnsAsync(
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken) =>
        GetConversation(userId, questionId).GetTurnsAsync(cancellationToken);

    public async Task<(IAsyncEnumerable<TutorEvent>? Reply, TutorError? Error)> AskAsync(
        Guid userId,
        Guid questionId,
        string message,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var notices = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        if (notices.Count == 0)
        {
            return (null, TutorError.ExamNoticeRequired);
        }

        var question = await GetQuestionAsync(notices, userId, questionId, cancellationToken);
        if (question is null)
        {
            return (null, TutorError.QuestionNotFound);
        }

        if (question.LastChoice is null)
        {
            return (null, TutorError.AnswerRequired);
        }

        var now = clock.GetUtcNow();
        if (await runner.FindReachedLimitAsync(userId, now, cancellationToken) is { } limit)
        {
            return (null, limit);
        }

        var history = await GetConversation(userId, questionId).GetHistoryAsync(cancellationToken);
        var turn = new TutorTurn { UserId = userId, QuestionId = questionId, Message = message, AskedAt = now };
        db.TutorTurns.Add(turn);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var prompt = TutorPromptBuilder.Build(question, history, message);
        return (runner.ReplyAsync(turn, prompt, cancellationToken), null);
    }

    private IQueryable<TutorTurn> GetConversation(Guid userId, Guid questionId) =>
        db.TutorTurns.Where(turn => turn.UserId == userId && turn.QuestionId == questionId);

    private Task<TutorQuestion?> GetQuestionAsync(
        IReadOnlyList<StudiedNotice> notices,
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken) =>
        PracticeQueries.AnswerableQuestions(db, notices.GetIds(), userId)
            .Where(question => question.Id == questionId)
            .WithLastChoice(userId)
            .Select(attempt => new TutorQuestion(
                attempt.Question.Topic.Subject.Name,
                attempt.Question.Topic.Name,
                attempt.Question.Exam.Board,
                attempt.Question.Type,
                attempt.Question.Passage!.Text,
                attempt.Question.Command,
                attempt.Question.Statement,
                attempt.Question.Options
                    .OrderBy(option => option.Letter)
                    .Select(option => new TutorOption(option.Letter, option.Text))
                    .ToList(),
                attempt.Question.CorrectChoice!,
                attempt.LastChoice))
            .SingleOrDefaultAsync(cancellationToken);
}

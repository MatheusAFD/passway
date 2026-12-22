using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Passway.Api.Practice;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Tutor;

internal sealed partial class TutorService(
    AppDbContext db,
    ITutorModel model,
    IOptions<TutorOptions> options,
    TimeProvider clock,
    ILogger<TutorService> logger)
{
    private const int TurnsInHistory = 10;

    public async Task<IReadOnlyList<TutorTurnResponse>> GetTurnsAsync(
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken) =>
        await FinishedTurns(userId, questionId)
            .OrderBy(turn => turn.AskedAt)
            .ThenBy(turn => turn.Id)
            .Select(turn => new TutorTurnResponse(turn.Id, turn.Message, turn.Reply!))
            .ToListAsync(cancellationToken);

    public async Task<(IAsyncEnumerable<TutorEvent>? Reply, TutorError? Error)> AskAsync(
        Guid userId,
        Guid questionId,
        string message,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var examNoticeId = await db.StudyGoals
            .Where(goal => goal.UserId == userId)
            .Select(goal => (Guid?)goal.ExamNoticeId)
            .SingleOrDefaultAsync(cancellationToken);
        if (examNoticeId is null)
        {
            return (null, TutorError.ExamNoticeRequired);
        }

        var question = await GetQuestionAsync(examNoticeId.Value, userId, questionId, cancellationToken);
        if (question is null)
        {
            return (null, TutorError.QuestionNotFound);
        }

        if (question.LastChoice is null)
        {
            return (null, TutorError.AnswerRequired);
        }

        var now = clock.GetUtcNow();
        if (await FindReachedLimitAsync(userId, now, cancellationToken) is { } limit)
        {
            return (null, limit);
        }

        var history = await GetHistoryAsync(userId, questionId, cancellationToken);
        var turn = new TutorTurn { UserId = userId, QuestionId = questionId, Message = message, AskedAt = now };
        db.TutorTurns.Add(turn);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var prompt = TutorPromptBuilder.Build(question, history, message);
        return (ReplyAsync(turn, prompt, cancellationToken), null);
    }

    // The provider's message can quote the conversation, so only the kind of failure goes to the log.
    [LoggerMessage(LogLevel.Warning, "The tutor failed: {Failure}.")]
    private partial void LogFailure(string failure);

    private static string Describe(Exception exception) =>
        exception is TutorModelException { Failure: TutorFailure.Declined }
            ? "A IA não pôde responder a isso. Tente perguntar de outro jeito."
            : "A explicação parou no meio. Tente de novo.";

    private async IAsyncEnumerable<TutorEvent> ReplyAsync(
        TutorTurn turn,
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var reply = new StringBuilder();
        Exception? failure = null;
        await using var events = model.ReplyAsync(prompt, cancellationToken).GetAsyncEnumerator(cancellationToken);
        while (true)
        {
            try
            {
                if (!await events.MoveNextAsync())
                {
                    break;
                }
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                failure = exception;
                break;
            }

            switch (events.Current)
            {
                case TutorModelText { Text: var text }:
                    reply.Append(text);
                    yield return new TutorDelta(text);
                    break;
                case TutorModelUsage usage:
                    turn.Model = usage.Model;
                    turn.InputTokens = usage.InputTokens;
                    turn.OutputTokens = usage.OutputTokens;
                    break;
            }
        }

        var fullReply = reply.ToString().Trim();
        if (failure is null && fullReply.Length == 0)
        {
            failure = new TutorModelException(TutorFailure.Interrupted);
        }

        if (failure is null)
        {
            turn.Reply = fullReply;
        }

        await db.SaveChangesAsync(cancellationToken);
        if (failure is null)
        {
            yield return new TutorDone(turn.Id);
        }
        else
        {
            LogFailure(failure is TutorModelException known ? $"{known.Failure}" : failure.GetType().Name);
            yield return new TutorFailed(Describe(failure));
        }
    }

    private IQueryable<TutorTurn> FinishedTurns(Guid userId, Guid questionId) =>
        db.TutorTurns
            .AsNoTracking()
            .Where(turn => turn.UserId == userId && turn.QuestionId == questionId && turn.Reply != null);

    private async Task<TutorError?> FindReachedLimitAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var turns = db.TutorTurns.Where(turn => turn.UserId == userId);
        var minuteAgo = now.AddMinutes(-1);
        if (await turns.CountAsync(turn => turn.AskedAt > minuteAgo, cancellationToken) >= options.Value.TurnsPerMinute)
        {
            return TutorError.MinuteLimit;
        }

        var dayAgo = now.AddDays(-1);
        return await turns.CountAsync(turn => turn.AskedAt > dayAgo, cancellationToken) >= options.Value.TurnsPerDay
            ? TutorError.DayLimit
            : null;
    }

    private async Task<IReadOnlyList<TutorExchange>> GetHistoryAsync(
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken)
    {
        var history = await FinishedTurns(userId, questionId)
            .OrderByDescending(turn => turn.AskedAt)
            .ThenByDescending(turn => turn.Id)
            .Take(TurnsInHistory)
            .Select(turn => new TutorExchange(turn.Message, turn.Reply!))
            .ToListAsync(cancellationToken);
        history.Reverse();
        return history;
    }

    private Task<TutorQuestion?> GetQuestionAsync(
        Guid examNoticeId,
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken) =>
        PracticeQueries.AvailableQuestions(db, examNoticeId)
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

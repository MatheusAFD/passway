using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Tutor;

internal sealed partial class TutorTurnRunner(
    AppDbContext db,
    ITutorModel model,
    IOptions<TutorOptions> options,
    ILogger<TutorTurnRunner> logger)
{
    public async Task<TutorError?> FindReachedLimitAsync(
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

    public async IAsyncEnumerable<TutorEvent> ReplyAsync(
        TutorTurn turn,
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var reply = new StringBuilder();
        Exception? failure = null;
        await using var events = model
            .ReplyAsync(prompt with { UserId = turn.UserId }, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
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
                case TutorModelSource { Source: var source } when !turn.Sources.Contains(source):
                    turn.Sources.Add(source);
                    yield return new TutorSourceUsed(source);
                    break;
                case TutorModelUsage usage:
                    turn.Model = usage.Model;
                    turn.InputTokens = usage.InputTokens;
                    turn.CachedInputTokens = usage.CachedInputTokens;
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

    [LoggerMessage(LogLevel.Warning, "The tutor failed: {Failure}.")]
    private partial void LogFailure(string failure);

    private static string Describe(Exception exception) =>
        exception is TutorModelException { Failure: TutorFailure.Declined }
            ? "A IA não pôde responder a isso. Tente perguntar de outro jeito."
            : "A explicação parou no meio. Tente de novo.";
}

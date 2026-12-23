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
        await using var events = AskModelAsync(turn.UserId, prompt, cancellationToken)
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
            foreach (var proposal in prompt.Proposals.Prepared)
            {
                yield return proposal;
            }

            yield return new TutorDone(turn.Id);
        }
        else
        {
            LogFailure(failure is TutorModelException known ? $"{known.Failure}" : failure.GetType().Name);
            yield return new TutorFailed(Describe(failure));
        }
    }

    private async IAsyncEnumerable<TutorModelEvent> AskModelAsync(
        Guid userId,
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var provider = await db.Users
            .Where(user => user.Id == userId)
            .Select(user => user.AiProvider)
            .SingleAsync(cancellationToken);
        await foreach (var modelEvent in model.ReplyAsync(prompt with { Provider = provider }, cancellationToken))
        {
            yield return modelEvent;
        }
    }

    [LoggerMessage(LogLevel.Warning, "The tutor failed: {Failure}.")]
    private partial void LogFailure(string failure);

    private static string Describe(Exception exception) => (exception as TutorModelException)?.Failure switch
    {
        TutorFailure.Declined => "A IA não pôde responder a isso. Tente perguntar de outro jeito.",
        TutorFailure.AccountNotChosen => "Escolha qual IA vai responder em \"Conectar IA\" e tente de novo.",
        TutorFailure.AccountNotConnected =>
            "A IA escolhida não está conectada. Abra \"Conectar IA\", veja o que falta e tente de novo.",
        TutorFailure.UsageLimit =>
            "Seu plano chegou ao limite de uso. Espere ele renovar ou troque de IA em \"Conectar IA\".",
        _ => "A explicação parou no meio. Tente de novo.",
    };
}

using Microsoft.EntityFrameworkCore;
using Passway.Data.Entities;

namespace Passway.Api.Tutor;

internal static class TutorQueries
{
    private const int TurnsInHistory = 10;

    public static async Task<IReadOnlyList<TutorTurnResponse>> GetTurnsAsync(
        this IQueryable<TutorTurn> conversation,
        CancellationToken cancellationToken) =>
        await conversation
            .Where(turn => turn.Reply != null)
            .OrderBy(turn => turn.AskedAt)
            .ThenBy(turn => turn.Id)
            .Select(turn => new TutorTurnResponse(turn.Id, turn.Message, turn.Reply!, turn.Sources))
            .ToListAsync(cancellationToken);

    public static async Task<IReadOnlyList<TutorExchange>> GetHistoryAsync(
        this IQueryable<TutorTurn> conversation,
        CancellationToken cancellationToken)
    {
        var history = await conversation
            .Where(turn => turn.Reply != null)
            .OrderByDescending(turn => turn.AskedAt)
            .ThenByDescending(turn => turn.Id)
            .Take(TurnsInHistory)
            .Select(turn => new TutorExchange(turn.Message, turn.Reply!))
            .ToListAsync(cancellationToken);
        history.Reverse();
        return history;
    }
}

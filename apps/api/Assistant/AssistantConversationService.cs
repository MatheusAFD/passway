using Microsoft.EntityFrameworkCore;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Assistant;

internal sealed class AssistantConversationService(AppDbContext db)
{
    private const int MaxConversations = 50;

    public async Task<IReadOnlyList<AssistantConversationResponse>> ListAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        await GetEarlierTurns(userId)
            .Where(turn => turn.Reply != null)
            .GroupBy(turn => turn.ArchivedAt)
            .OrderByDescending(turns => turns.Key)
            .Take(MaxConversations)
            .Select(turns => new AssistantConversationResponse(
                turns.OrderBy(turn => turn.AskedAt).ThenBy(turn => turn.Id).Select(turn => turn.Id).First(),
                turns.OrderBy(turn => turn.AskedAt).ThenBy(turn => turn.Id).Select(turn => turn.Message).First(),
                turns.Count(),
                turns.Max(turn => turn.AskedAt)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TutorTurnResponse>?> GetTurnsAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var archivedAt = await GetEarlierTurns(userId)
            .Where(turn => turn.Id == id)
            .Select(turn => turn.ArchivedAt)
            .SingleOrDefaultAsync(cancellationToken);

        return archivedAt is null
            ? null
            : await GetEarlierTurns(userId)
                .Where(turn => turn.ArchivedAt == archivedAt)
                .GetTurnsAsync(cancellationToken);
    }

    private IQueryable<TutorTurn> GetEarlierTurns(Guid userId) =>
        db.TutorTurns
            .AsNoTracking()
            .Where(turn => turn.UserId == userId && turn.QuestionId == null && turn.ArchivedAt != null);
}

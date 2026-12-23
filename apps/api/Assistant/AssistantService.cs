using Microsoft.EntityFrameworkCore;
using Passway.Api.MockExams;
using Passway.Api.StudyGoals;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Assistant;

internal sealed class AssistantService(
    AppDbContext db,
    TutorTurnRunner runner,
    AssistantTools tools,
    AssistantProposalTools proposalTools,
    AssistantRadarTools radarTools,
    MockExamService mockExams,
    TimeProvider clock)
{
    public Task<IReadOnlyList<TutorTurnResponse>> GetTurnsAsync(Guid userId, CancellationToken cancellationToken) =>
        GetConversation(userId).GetTurnsAsync(cancellationToken);

    public async Task<(IAsyncEnumerable<TutorEvent>? Reply, TutorError? Error)> AskAsync(
        Guid userId,
        string message,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var notices = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        if (notices.Count == 0)
        {
            return (null, TutorError.ExamNoticeRequired);
        }

        if (await mockExams.IsAnyRunningAsync(userId, cancellationToken))
        {
            return (null, TutorError.MockExamRunning);
        }

        var now = clock.GetUtcNow();
        if (await runner.FindReachedLimitAsync(userId, now, cancellationToken) is { } limit)
        {
            return (null, limit);
        }

        var history = await GetConversation(userId).GetHistoryAsync(cancellationToken);
        var turn = new TutorTurn { UserId = userId, Message = message, AskedAt = now };
        db.TutorTurns.Add(turn);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var proposals = new TutorProposals();
        var prompt = new TutorPrompt(AssistantInstructions.Text, QuestionContext: null, history, message)
        {
            Tools =
            [
                .. tools.CreateFor(userId, notices),
                .. radarTools.CreateFor(userId),
                .. proposalTools.CreateFor(notices, proposals),
            ],
            Proposals = proposals,
        };
        return (runner.ReplyAsync(turn, prompt, cancellationToken), null);
    }

    public Task ClearAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return GetConversation(userId).ExecuteUpdateAsync(
            turns => turns.SetProperty(turn => turn.ArchivedAt, now),
            cancellationToken);
    }

    private IQueryable<TutorTurn> GetConversation(Guid userId) =>
        db.TutorTurns.Where(turn => turn.UserId == userId && turn.QuestionId == null && turn.ArchivedAt == null);
}

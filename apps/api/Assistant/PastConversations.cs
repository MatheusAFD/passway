using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;
using static Passway.Api.Assistant.ToolAnswer;

namespace Passway.Api.Assistant;

internal sealed class PastConversations(AppDbContext db, TimeProvider clock)
{
    public const int MaxConversations = 10;

    public const int MaxExchanges = 5;

    public const int MaxReplyLength = 1500;

    private const int MaxOpeningLength = 200;

    private const int MessageBeingAnswered = 1;

    private const int CurrentConversation = 1;

    public async Task<string> AnswerAsync(
        Guid userId,
        string[] words,
        int skip,
        CancellationToken cancellationToken)
    {
        var answered = db.TutorTurns.AsNoTracking().Where(turn => turn.UserId == userId && turn.Reply != null);
        if (!await answered.AnyAsync(cancellationToken))
        {
            return Explain("Esta é a primeira conversa da pessoa neste app. Não há nada antes da mensagem de agora.");
        }

        return words.Length == 0
            ? await DescribeAsync(answered, skip, cancellationToken)
            : await SearchAsync(userId, words, skip, cancellationToken);
    }

    private static string Cut(string text, int length)
    {
        if (text.Length <= length)
        {
            return text;
        }

        return $"{text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)]}…";
    }

    private static DateOnly GetDate(DateTimeOffset instant) => DateOnly.FromDateTime(instant.ToSaoPaulo());

    private static QuestionTopic? FindTopic(Dictionary<Guid, QuestionTopic> topics, Guid? questionId) =>
        questionId is { } id ? topics[id] : null;

    private async Task<string> DescribeAsync(
        IQueryable<TutorTurn> answered,
        int skip,
        CancellationToken cancellationToken)
    {
        var current = answered.Where(turn => turn.QuestionId == null && turn.ArchivedAt == null);
        var earlier = answered
            .Where(turn => turn.QuestionId != null || turn.ArchivedAt != null)
            .GroupBy(turn => new { turn.QuestionId, turn.ArchivedAt });
        var earlierCount = await earlier.CountAsync(cancellationToken);
        var conversations = await earlier
            .Select(turns => new
            {
                turns.Key.QuestionId,
                turns.Key.ArchivedAt,
                StartedAt = turns.Min(turn => turn.AskedAt),
                LastAskedAt = turns.Max(turn => turn.AskedAt),
                Messages = turns.Count(),
                Opening = turns
                    .OrderBy(turn => turn.AskedAt)
                    .ThenBy(turn => turn.Id)
                    .Select(turn => turn.Message)
                    .First(),
            })
            .OrderByDescending(conversation => conversation.LastAskedAt)
            .ThenBy(conversation => conversation.QuestionId)
            .ThenBy(conversation => conversation.ArchivedAt)
            .Skip(skip)
            .Take(MaxConversations)
            .ToListAsync(cancellationToken);
        var topics = await GetTopicsAsync(
            conversations.Select(conversation => conversation.QuestionId),
            cancellationToken);

        return Serialize(new
        {
            today = clock.GetSaoPauloToday(),
            counting = "Os totais incluem a conversa atual e a mensagem de agora. A lista conversations traz só as "
                + "outras. Mensagens que ficaram sem resposta não contam.",
            totalConversations = earlierCount + CurrentConversation,
            earlierConversations = earlierCount,
            messagesFromPerson = await answered.CountAsync(cancellationToken) + MessageBeingAnswered,
            firstConversationOn = GetDate(await answered.MinAsync(turn => turn.AskedAt, cancellationToken)),
            currentConversation = new
            {
                messagesFromPerson = await current.CountAsync(cancellationToken) + MessageBeingAnswered,
            },
            conversations = conversations.Select(conversation => new
            {
                startedOn = GetDate(conversation.StartedAt),
                lastMessageOn = GetDate(conversation.LastAskedAt),
                messagesFromPerson = conversation.Messages,
                startedWith = Cut(conversation.Opening, MaxOpeningLength),
                questionSubject = FindTopic(topics, conversation.QuestionId)?.Subject,
                questionTopic = FindTopic(topics, conversation.QuestionId)?.Name,
            }),
        });
    }

    private async Task<string> SearchAsync(
        Guid userId,
        string[] words,
        int skip,
        CancellationToken cancellationToken)
    {
        var matches = FindExchanges(userId, words);
        var total = await matches.CountAsync(cancellationToken);
        if (total == 0)
        {
            return Explain("Nenhuma conversa tem essas palavras. Tente uma palavra só, ou outra parecida.");
        }

        var exchanges = await matches
            .OrderByDescending(turn => turn.AskedAt)
            .ThenByDescending(turn => turn.Id)
            .Skip(skip)
            .Take(MaxExchanges)
            .Select(turn => new { turn.QuestionId, turn.ArchivedAt, turn.AskedAt, turn.Message, Reply = turn.Reply! })
            .ToListAsync(cancellationToken);
        var topics = await GetTopicsAsync(exchanges.Select(exchange => exchange.QuestionId), cancellationToken);

        return Serialize(new
        {
            today = clock.GetSaoPauloToday(),
            total,
            exchanges = exchanges.Select(exchange => new
            {
                date = GetDate(exchange.AskedAt),
                isCurrentConversation = exchange is { QuestionId: null, ArchivedAt: null },
                questionSubject = FindTopic(topics, exchange.QuestionId)?.Subject,
                questionTopic = FindTopic(topics, exchange.QuestionId)?.Name,
                exchange.Message,
                reply = Cut(exchange.Reply, MaxReplyLength),
                isReplyCut = exchange.Reply.Length > MaxReplyLength,
            }),
        });
    }

    private IQueryable<TutorTurn> FindExchanges(Guid userId, string[] words) =>
        db.TutorTurns
            .FromSql(
                $"""
                SELECT turn.*
                FROM "TutorTurns" AS turn
                LEFT JOIN "Questions" AS question ON question."Id" = turn."QuestionId"
                LEFT JOIN "Topics" AS topic ON topic."Id" = question."TopicId"
                LEFT JOIN "Subjects" AS subject ON subject."Id" = topic."SubjectId"
                CROSS JOIN LATERAL (
                    SELECT lower(regexp_replace(
                        normalize(concat_ws(' ', turn."Message", turn."Reply", topic."Name", subject."Name"), NFD),
                        '[\u0300-\u036f]',
                        '',
                        'g')) AS content
                ) AS searched
                WHERE turn."UserId" = {userId}
                    AND turn."Reply" IS NOT NULL
                    AND NOT EXISTS (
                        SELECT 1 FROM unnest({words}) AS word WHERE strpos(searched.content, word) = 0)
                """)
            .AsNoTracking();

    private async Task<Dictionary<Guid, QuestionTopic>> GetTopicsAsync(
        IEnumerable<Guid?> questionIds,
        CancellationToken cancellationToken)
    {
        var ids = questionIds.OfType<Guid>().Distinct().ToList();
        return await db.Questions
            .Where(question => ids.Contains(question.Id))
            .Select(question => new { question.Id, Subject = question.Topic.Subject.Name, question.Topic.Name })
            .ToDictionaryAsync(
                question => question.Id,
                question => new QuestionTopic(question.Subject, question.Name),
                cancellationToken);
    }

    private sealed record QuestionTopic(string Subject, string Name);
}

using Microsoft.EntityFrameworkCore;
using Passway.Api.Practice;
using Passway.Api.StudyGoals;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyPlans;

internal sealed class StudySessionService(AppDbContext db, TimeProvider clock)
{
    public async Task<(StudySessionDetailsResponse? Session, StudyPlanError? Error)> CreateAsync(
        Guid userId,
        int minutes,
        string? topicSlug,
        Guid idempotencyKey,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var storedId = await db.GetSessionsOf(userId)
            .Where(session => session.IdempotencyKey == idempotencyKey)
            .Select(session => (Guid?)session.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (storedId is not null)
        {
            return (await GetAsync(userId, storedId.Value, cancellationToken), null);
        }

        var today = clock.GetSaoPauloToday();
        var studied = await db.GetStudiedNoticesAsync(userId, today, cancellationToken);
        if (studied.Count == 0)
        {
            return (null, StudyPlanError.NoExamNotice);
        }

        if (topicSlug is null && studied[0].HasExamPassed)
        {
            return (null, StudyPlanError.ExamPassed);
        }

        var topicId = topicSlug is null
            ? (await db.SuggestTopicAsync(userId, studied, today, cancellationToken))?.Id
            : await FindTopicAsync(studied, topicSlug, cancellationToken);
        if (topicId is null)
        {
            return (null, null);
        }

        var id = await AddExtraAsync(
            userId, studied[0], topicId.Value, minutes, idempotencyKey, cancellationToken);
        var session = await GetAsync(userId, id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (session, null);
    }

    public async Task<StudySessionDetailsResponse?> StartAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var session = await db.GetSessionsOf(userId)
            .Include(session => session.Topic)
            .SingleOrDefaultAsync(session => session.Id == id, cancellationToken);
        if (session is null || !CanBeOpened(session))
        {
            return null;
        }

        if (session.StartedAt is null)
        {
            var questions = await ChooseQuestionsAsync(userId, session, cancellationToken);
            session.StartedAt = clock.GetUtcNow();
            db.StudySessionQuestions.AddRange(questions.Ids.Select((questionId, index) => new StudySessionQuestion
            {
                StudySessionId = session.Id,
                Position = index + 1,
                QuestionId = questionId,
            }));
            await db.SaveChangesAsync(cancellationToken);
        }

        var details = await GetAsync(userId, id, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return details;
    }

    public async Task<StudySessionDetailsResponse?> GetAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var session = await db.GetSessionsOf(userId)
            .AsNoTracking()
            .Include(session => session.Topic!.Subject)
            .SingleOrDefaultAsync(session => session.Id == id, cancellationToken);
        if (session is null)
        {
            return null;
        }

        var chosen = await GetChosenQuestionsAsync(userId, session, cancellationToken);
        var questions = await GetChosenOf(id)
            .Select(chosen => chosen.Question)
            .Select(PracticeQueries.ToResponse)
            .ToDictionaryAsync(question => question.Id, cancellationToken);
        var notices = await db.GetServedNoticesAsync(userId, cancellationToken);
        var similarTopics = await db.GetSimilarTopicsAsync(notices, cancellationToken);
        var minutes = session.GetMinutes();

        return new StudySessionDetailsResponse(
            session.Id,
            session.Kind,
            session.Date,
            session.StartsAt,
            session.EndsAt,
            minutes,
            session.IsExtra,
            session.Topic?.Slug,
            session.Topic?.Name,
            session.Topic?.Subject.Name,
            [
                .. notices
                    .Where(notice => notice.IsServedBy(session.Date, session.TopicId))
                    .Select(notice => notice.Slug),
            ],
            notices.DescribeSimilarTopics(similarTopics, session.Date, session.TopicId),
            session.StartedAt,
            session.CompletedAt is not null,
            session.StartedAt is null ? null : SessionSplit.For(minutes, chosen.Count).ReadingMinutes,
            chosen.Count(question => question.Choice is not null),
            session.TopicId is null ? 0 : chosen.Count(question => question.TopicId != session.TopicId),
            [.. chosen.Select(question => ToResponse(question, questions[question.QuestionId]))]);
    }

    public async Task<bool> SetCompletedAsync(
        Guid userId,
        Guid sessionId,
        bool isCompleted,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var session = await db.GetSessionsOf(userId)
            .SingleOrDefaultAsync(session => session.Id == sessionId, cancellationToken);
        if (session is null || !CanBeOpened(session))
        {
            return false;
        }

        if (isCompleted)
        {
            session.CompletedAt ??= clock.GetUtcNow();
        }
        else if (session.CompletedAt is not null)
        {
            session.CompletedAt = null;
            session.ReopenedAt = clock.GetUtcNow();
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private bool CanBeOpened(StudySession session) => session.StartedAt is not null || IsOfThisWeek(session);

    private bool IsOfThisWeek(StudySession session) =>
        session.Date.GetMonday() == clock.GetSaoPauloToday().GetMonday();

    private Task<Guid?> FindTopicAsync(
        IReadOnlyList<StudiedNotice> studied,
        string slug,
        CancellationToken cancellationToken)
    {
        var noticeIds = studied.GetIds();
        return db.ExamNotices
            .Where(notice => noticeIds.Contains(notice.Id))
            .SelectMany(notice => notice.Subjects)
            .SelectMany(subject => subject.Items)
            .SelectMany(item => item.Topics)
            .Where(topic => topic.Slug == slug)
            .Select(topic => (Guid?)topic.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<Guid> AddExtraAsync(
        Guid userId,
        StudiedNotice primary,
        Guid topicId,
        int minutes,
        Guid idempotencyKey,
        CancellationToken cancellationToken)
    {
        var now = clock.GetSaoPauloNow();
        var today = DateOnly.FromDateTime(now);
        var startsAt = new TimeOnly(now.Hour, now.Minute);
        var week = await db.GetOrAddWeekAsync(
            userId,
            today.GetMonday(),
            primary.Id,
            primary.ExamDate,
            cancellationToken);
        var session = new StudySession
        {
            StudyWeekId = week.Id,
            Date = today,
            StartsAt = startsAt,
            EndsAt = startsAt.AddMinutes(minutes),
            Kind = StudySessionKind.Study,
            TopicId = topicId,
            IsExtra = true,
            IdempotencyKey = idempotencyKey,
        };
        db.StudySessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
        return session.Id;
    }

    private async Task<SessionQuestions> ChooseQuestionsAsync(
        Guid userId,
        StudySession session,
        CancellationToken cancellationToken)
    {
        var studied = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        var available = await PracticeQueries.AvailableQuestions(db, studied.GetIds())
            .OrderByNewestExam()
            .WithLastChoice(userId)
            .Select(attempt => new
            {
                attempt.Question.Id,
                attempt.Question.TopicId,
                attempt.Question.Topic.SubjectId,
                attempt.Question.CorrectChoice,
                attempt.LastChoice,
            })
            .ToListAsync(cancellationToken);

        return SessionQuestions.Choose(
            session.GetMinutes(),
            session.GetSessionTopic(),
            [
                .. available.Select(question => new SessionQuestion(
                    question.Id,
                    new SessionTopic(question.TopicId, question.SubjectId),
                    GetState(question.LastChoice, question.CorrectChoice))),
            ]);
    }

    private static QuestionState GetState(string? lastChoice, string? correctChoice)
    {
        if (lastChoice is null)
        {
            return QuestionState.New;
        }

        return lastChoice == correctChoice ? QuestionState.Right : QuestionState.Wrong;
    }

    private IQueryable<StudySessionQuestion> GetChosenOf(Guid sessionId) =>
        db.StudySessionQuestions
            .AsNoTracking()
            .Where(chosen => chosen.StudySessionId == sessionId
                && !chosen.Question.IsVoided
                && chosen.Question.UnusableReason == null);

    private Task<List<ChosenQuestion>> GetChosenQuestionsAsync(
        Guid userId,
        StudySession session,
        CancellationToken cancellationToken) =>
        GetChosenOf(session.Id)
            .OrderBy(chosen => chosen.Position)
            .Select(chosen => new ChosenQuestion(
                chosen.Position,
                chosen.QuestionId,
                chosen.Question.TopicId,
                chosen.Question.CorrectChoice!,
                chosen.Question.Answers
                    .Where(answer => answer.UserId == userId && answer.AnsweredAt > session.StartedAt)
                    .OrderByDescending(answer => answer.AnsweredAt)
                    .ThenByDescending(answer => answer.Id)
                    .Select(answer => answer.Choice)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

    private static StudySessionQuestionResponse ToResponse(
        ChosenQuestion chosen,
        PracticeQuestionResponse question) => new(
        chosen.Position,
        question,
        chosen.Choice,
        chosen.Choice is null
            ? null
            : new AnswerResultResponse(chosen.Choice == chosen.CorrectChoice, chosen.CorrectChoice));

    private sealed record ChosenQuestion(
        int Position,
        Guid QuestionId,
        Guid TopicId,
        string CorrectChoice,
        string? Choice);
}

using Microsoft.EntityFrameworkCore;
using Passway.Api.Practice;
using Passway.Api.StudyGoals;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyPlans;

internal sealed class StudyNowService(AppDbContext db, TimeProvider clock)
{
    public async Task<StudyNowResponse> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await FindRunningMockExamAsync(userId, cancellationToken) is { } mockExam)
        {
            return Respond(StudyNowCase.ContinueMockExam, StudyNowReason.MockExamRunning) with { MockExam = mockExam };
        }

        var now = clock.GetSaoPauloNow();
        var today = DateOnly.FromDateTime(now);
        var week = await FindWeekAsync(userId, today, cancellationToken);
        var studied = await db.GetStudiedNoticesAsync(userId, today, cancellationToken);
        var served = await db.GetServedNoticesAsync(userId, cancellationToken);
        var sessions = (week?.Sessions ?? []).Where(session => IsOffered(session, served)).ToList();
        List<DaySession> daySessions = [.. sessions.Select(ToDaySession)];

        if (StudyNowRules.FindSession(daySessions, now) is { } next)
        {
            var session = sessions.Single(session => session.Id == next.SessionId);
            return await OfferSessionAsync(userId, next, session, studied, served, cancellationToken);
        }

        if (studied.Count == 0)
        {
            return Respond(StudyNowCase.NoExamNotice, StudyNowReason.NoExamNotice);
        }

        if (studied[0].HasExamPassed)
        {
            return Respond(StudyNowCase.NoExamNotice, StudyNowReason.ExamPassed);
        }

        var offer = StudyNowRules.IsDoneForToday(daySessions, today)
            ? Respond(StudyNowCase.DoneForToday, StudyNowReason.AllDone)
            : Respond(StudyNowCase.NothingPlanned, await ExplainEmptyDayAsync(userId, week, cancellationToken));
        return await SuggestTopicAsync(userId, offer, studied, served, today, cancellationToken);
    }

    private Task<StudyNowMockExamResponse?> FindRunningMockExamAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return db.MockExams
            .Where(mockExam => mockExam.UserId == userId && mockExam.SubmittedAt == null && now < mockExam.EndsAt)
            .Select(mockExam => new StudyNowMockExamResponse(mockExam.Id, mockExam.ExamNotice.Name, mockExam.EndsAt))
            .SingleOrDefaultAsync(cancellationToken);
    }

    private Task<StudyWeek?> FindWeekAsync(Guid userId, DateOnly today, CancellationToken cancellationToken)
    {
        var startsOn = today.GetMonday();
        return db.StudyWeeks
            .AsNoTracking()
            .Include(week => week.Sessions)
            .ThenInclude(session => session.Topic!.Subject)
            .SingleOrDefaultAsync(week => week.UserId == userId && week.StartsOn == startsOn, cancellationToken);
    }

    private static bool IsOffered(StudySession session, List<ServedNotice> served) =>
        session.StartedAt is not null
        || session.CompletedAt is not null
        || served.Exists(notice => notice.IsServedBy(session.Date, session.TopicId));

    private static DaySession ToDaySession(StudySession session) => new(
        session.Id,
        new StudySlot(session.Date, session.StartsAt, session.EndsAt),
        session.StartedAt?.ToSaoPaulo(),
        session.IsExtra,
        session.CompletedAt is not null);

    private async Task<StudyNowResponse> OfferSessionAsync(
        Guid userId,
        NextSession next,
        StudySession session,
        IReadOnlyList<StudiedNotice> studied,
        List<ServedNotice> served,
        CancellationToken cancellationToken)
    {
        var offer = Respond(next.Case, next.Reason) with
        {
            Session = new StudyNowSessionResponse(
                session.Id,
                session.Kind,
                session.Date,
                session.StartsAt,
                session.EndsAt,
                session.IsExtra),
            ExamNotices = GetExamNotices(served, session.Date, session.TopicId),
            SuggestedMinutes = session.GetMinutes(),
        };
        if (session.Topic is not { } topic)
        {
            return offer;
        }

        var totals = await PracticeQueries.GetTopicTotalsAsync(db, studied.GetIds(), userId, cancellationToken);
        var total = totals.GetValueOrDefault(topic.Id);
        return offer with { Topic = Describe(topic, total?.Answered ?? 0, total?.Correct ?? 0) };
    }

    private async Task<StudyNowReason> ExplainEmptyDayAsync(
        Guid userId,
        StudyWeek? week,
        CancellationToken cancellationToken)
    {
        if (!await db.StudyAvailabilities.AnyAsync(time => time.UserId == userId, cancellationToken))
        {
            return StudyNowReason.NoRoutine;
        }

        return week?.PlannedAt is null ? StudyNowReason.WeekNotPlanned : StudyNowReason.FreeDay;
    }

    private async Task<StudyNowResponse> SuggestTopicAsync(
        Guid userId,
        StudyNowResponse offer,
        IReadOnlyList<StudiedNotice> studied,
        List<ServedNotice> served,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var suggested = await db.SuggestTopicAsync(userId, studied, today, cancellationToken);
        if (suggested is null)
        {
            return offer;
        }

        var topic = await db.Topics
            .AsNoTracking()
            .Include(topic => topic.Subject)
            .SingleAsync(topic => topic.Id == suggested.Id, cancellationToken);
        return offer with
        {
            Topic = Describe(topic, suggested.Answered, suggested.Correct),
            ExamNotices = GetExamNotices(served, today, topic.Id),
            SuggestedMinutes = ExtraSessionRules.SuggestedMinutes,
        };
    }

    private static StudyNowTopicResponse Describe(Topic topic, int answered, int correct) => new(
        topic.Slug,
        topic.Name,
        topic.Subject.Name,
        TopicSuggestion.Explain(answered, correct),
        answered,
        correct);

    private static List<StudyNowExamNoticeResponse> GetExamNotices(
        List<ServedNotice> served,
        DateOnly date,
        Guid? topicId) =>
    [
        .. served
            .Where(notice => notice.IsServedBy(date, topicId))
            .Select(notice => new StudyNowExamNoticeResponse(notice.Slug, notice.Name, notice.ExamDate)),
    ];

    private static StudyNowResponse Respond(StudyNowCase studyCase, StudyNowReason reason) => new(
        studyCase,
        reason,
        MockExam: null,
        Session: null,
        Topic: null,
        ExamNotices: [],
        SuggestedMinutes: null);
}

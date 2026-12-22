using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Passway.Api.MockExams;
using Passway.Api.Practice;
using Passway.Api.StudyPlans;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain;

namespace Passway.Api.Assistant;

internal sealed class AssistantTools(
    AppDbContext db,
    StudyPlanService studyPlans,
    MockExamService mockExams,
    TimeProvider clock)
{
    private const string TopicParameter = "topic";

    private const string OnlyWrongParameter = "only_wrong";

    private const string SkipParameter = "skip";

    private const int MaxQuestions = 3;

    private const int MaxMockExams = 5;

    private const int MaxWeakTopics = 5;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter() },
    };

    public IReadOnlyList<TutorTool> CreateFor(Guid userId, Guid examNoticeId) =>
    [
        new(
            "get_exam_notice",
            "Edital que a pessoa escolheu: nome, banca, data da prova, dias que faltam, nota mínima e o peso de "
                + "cada matéria. Use para falar da prova ou do que mais vale pontos.",
            TutorSource.ExamNotice,
            Parameters: [],
            (_, cancellationToken) => GetExamNoticeAsync(userId, cancellationToken)),
        new(
            "get_progress",
            "Acertos da pessoa nas questões de prática e de simulado, pela última resposta em cada questão. Sem "
                + "topic, traz o total por matéria e os assuntos mais fracos. Com topic, detalha os assuntos.",
            TutorSource.Progress,
            [new(TopicParameter, "string", "Matéria ou assunto, como \"Direito Administrativo\" ou \"crase\".")],
            (input, cancellationToken) => GetProgressAsync(userId, examNoticeId, input, cancellationToken)),
        new(
            "get_study_week",
            "Sessões de estudo desta semana, com dia, horário, assunto e se já foram feitas. Diz também a data de "
                + "hoje. Use para \"o que estudo hoje\" e para falar do plano.",
            TutorSource.StudyWeek,
            Parameters: [],
            (_, cancellationToken) => GetStudyWeekAsync(userId, examNoticeId, cancellationToken)),
        new(
            "get_answered_questions",
            $"Questões que a pessoa já respondeu, da mais recente para a mais antiga, até {MaxQuestions} por vez, com "
                + "enunciado, gabarito oficial e a resposta dela. Use para explicar erros.",
            TutorSource.Questions,
            [
                new(TopicParameter, "string", "Matéria ou assunto. Sem isso, traz de todos."),
                new(OnlyWrongParameter, "boolean", "true traz só as erradas e é o padrão. false traz todas."),
                new(SkipParameter, "integer", "Quantas pular, para ver as seguintes."),
            ],
            (input, cancellationToken) => GetAnsweredQuestionsAsync(userId, examNoticeId, input, cancellationToken)),
        new(
            "get_mock_exams",
            $"Últimos {MaxMockExams} simulados entregues, com nota, e o desempenho por matéria do mais recente.",
            TutorSource.MockExams,
            Parameters: [],
            (_, cancellationToken) => GetMockExamsAsync(userId, cancellationToken)),
    ];

    private static string Serialize(object value) => JsonSerializer.Serialize(value, JsonOptions);

    private static string Explain(string message) => Serialize(new { message });

    private static decimal? GetPercent(decimal part, decimal total) =>
        total == 0 ? null : Math.Round(part / total * 100, MidpointRounding.AwayFromZero);

    private static bool IsAbout(string name, string wanted)
    {
        var normalizedName = Normalize(name);
        var normalizedWanted = Normalize(wanted);
        return normalizedName.Contains(normalizedWanted, StringComparison.Ordinal)
            || normalizedWanted.Contains(normalizedName, StringComparison.Ordinal);
    }

    private static string Normalize(string text) => string.Concat(text
        .Trim()
        .ToLowerInvariant()
        .Normalize(NormalizationForm.FormD)
        .Where(letter => CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark));

    private static List<TopicProgress> FindTopics(IReadOnlyList<SubjectProgressResponse> subjects, string? wanted)
    {
        var topics = subjects.SelectMany(
            subject => subject.Topics,
            (subject, topic) => new TopicProgress(
                topic.Slug,
                subject.Name,
                topic.Name,
                topic.Available,
                topic.Answered,
                topic.Correct,
                GetPercent(topic.Correct, topic.Answered)));

        return
        [
            .. topics.Where(topic => wanted is null
                || IsAbout(topic.SubjectName, wanted)
                || IsAbout(topic.Name, wanted)),
        ];
    }

    private static string ExplainUnknownTopic(IReadOnlyList<SubjectProgressResponse> subjects) => Serialize(new
    {
        message = "Esse assunto não está no edital escolhido.",
        subjects = subjects.Select(subject => subject.Name),
    });

    private async Task<string> GetExamNoticeAsync(Guid userId, CancellationToken cancellationToken)
    {
        var goal = await db.StudyGoals
            .AsNoTracking()
            .AsSplitQuery()
            .Include(goal => goal.ExamNotice.Subjects.OrderBy(subject => subject.Position))
            .SingleAsync(goal => goal.UserId == userId, cancellationToken);
        var notice = goal.ExamNotice;
        var examDate = goal.ExamDate ?? notice.ExamDate;
        var today = clock.GetSaoPauloToday();
        var shares = ExamShare.Calculate(
            [.. notice.Subjects.Select(subject => new SubjectWeight(subject.Weight, subject.QuestionCount))]);

        return Serialize(new
        {
            notice.Name,
            notice.Organization,
            notice.Board,
            today,
            examDate,
            daysLeft = examDate?.DayNumber - today.DayNumber,
            notice.ExamDurationMinutes,
            notice.WrongAnswerPenalty,
            notice.MinimumScore,
            subjects = notice.Subjects.Zip(shares, (subject, share) => new
            {
                subject.Name,
                subject.QuestionCount,
                subject.Weight,
                examSharePercent = Math.Round(share * 100, 1, MidpointRounding.AwayFromZero),
            }),
        });
    }

    private async Task<string> GetProgressAsync(
        Guid userId,
        Guid examNoticeId,
        TutorToolInput input,
        CancellationToken cancellationToken)
    {
        var subjects = await PracticeQueries.GetProgressAsync(db, examNoticeId, userId, cancellationToken);
        var wanted = input.GetString(TopicParameter);
        var topics = FindTopics(subjects, wanted);
        if (wanted is not null)
        {
            return topics.Count == 0 ? ExplainUnknownTopic(subjects) : Serialize(new { topics });
        }

        var answered = subjects.Sum(subject => subject.Answered);
        var correct = subjects.Sum(subject => subject.Correct);
        return Serialize(new
        {
            available = subjects.Sum(subject => subject.Available),
            answered,
            correct,
            accuracyPercent = GetPercent(correct, answered),
            subjects = subjects.Select(subject => new
            {
                subject.Name,
                subject.Available,
                subject.Answered,
                subject.Correct,
                accuracyPercent = GetPercent(subject.Correct, subject.Answered),
            }),
            weakestTopics = topics
                .Where(topic => topic.Correct < topic.Answered)
                .OrderBy(topic => topic.AccuracyPercent)
                .ThenByDescending(topic => topic.Answered)
                .Take(MaxWeakTopics),
            topicsNotStarted = topics.Count(topic => topic is { Available: > 0, Answered: 0 }),
        });
    }

    private async Task<string> GetStudyWeekAsync(
        Guid userId,
        Guid examNoticeId,
        CancellationToken cancellationToken)
    {
        var sessions = await studyPlans.GetPlannedSessionsAsync(userId, examNoticeId, cancellationToken);
        var today = clock.GetSaoPauloToday();
        if (sessions.Count == 0)
        {
            return Explain("Não há sessões montadas para esta semana. A página Sua semana monta o plano ao ser aberta.");
        }

        return Serialize(new
        {
            today,
            todayIs = today.DayOfWeek,
            sessions = sessions.Select(session => new
            {
                session.Date,
                session.Date.DayOfWeek,
                session.StartsAt,
                session.EndsAt,
                session.Kind,
                session.SubjectName,
                session.TopicName,
                session.ReadingMinutes,
                session.QuestionCount,
                status = GetStatus(session, today),
            }),
        });
    }

    private static string GetStatus(StudySessionResponse session, DateOnly today)
    {
        if (session.IsCompleted)
        {
            return "done";
        }

        return session.Date < today ? "missed" : "pending";
    }

    private async Task<string> GetAnsweredQuestionsAsync(
        Guid userId,
        Guid examNoticeId,
        TutorToolInput input,
        CancellationToken cancellationToken)
    {
        var attempts = PracticeQueries.AvailableQuestions(db, examNoticeId)
            .WithLastChoice(userId)
            .Where(attempt => attempt.LastChoice != null);
        if (input.GetBoolean(OnlyWrongParameter) ?? true)
        {
            attempts = attempts.Where(attempt => attempt.LastChoice != attempt.Question.CorrectChoice);
        }

        if (input.GetString(TopicParameter) is { } wanted)
        {
            var subjects = await PracticeQueries.GetProgressAsync(db, examNoticeId, userId, cancellationToken);
            var slugs = FindTopics(subjects, wanted).Select(topic => topic.Slug).ToList();
            if (slugs.Count == 0)
            {
                return ExplainUnknownTopic(subjects);
            }

            attempts = attempts.Where(attempt => slugs.Contains(attempt.Question.Topic.Slug));
        }

        var total = await attempts.CountAsync(cancellationToken);
        var questions = await attempts
            .OrderByDescending(attempt => attempt.Question.Answers
                .Where(answer => answer.UserId == userId)
                .Max(answer => answer.AnsweredAt))
            .ThenBy(attempt => attempt.Question.Id)
            .Skip(Math.Max(0, input.GetInt32(SkipParameter) ?? 0))
            .Take(MaxQuestions)
            .Select(attempt => new
            {
                Subject = attempt.Question.Topic.Subject.Name,
                Topic = attempt.Question.Topic.Name,
                attempt.Question.Exam.Board,
                attempt.Question.Exam.Year,
                attempt.Question.Type,
                Passage = attempt.Question.Passage!.Text,
                attempt.Question.Command,
                attempt.Question.Statement,
                Options = attempt.Question.Options
                    .OrderBy(option => option.Letter)
                    .Select(option => new { option.Letter, option.Text })
                    .ToList(),
                attempt.Question.CorrectChoice,
                PersonChoice = attempt.LastChoice,
            })
            .ToListAsync(cancellationToken);

        return Serialize(new { total, choices = "C = Certo, E = Errado", questions });
    }

    private async Task<string> GetMockExamsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var past = await mockExams.GetPastAsync(userId, cancellationToken);
        if (past.Count == 0)
        {
            return Explain("A pessoa ainda não entregou nenhum simulado.");
        }

        var (latest, _) = await mockExams.GetResultAsync(userId, past[0].Id, cancellationToken);
        return Serialize(new
        {
            total = past.Count,
            mockExams = past.Take(MaxMockExams).Select(mockExam => new
            {
                mockExam.Name,
                mockExam.Kind,
                date = DateOnly.FromDateTime(mockExam.StartedAt.ToSaoPaulo()),
                mockExam.QuestionCount,
                mockExam.Points,
                mockExam.MaxPoints,
                scorePercent = GetPercent(mockExam.Points, mockExam.MaxPoints),
            }),
            latest = new
            {
                latest!.MinutesSpent,
                latest.MinimumPoints,
                latest.ReachedMinimum,
                latest.Correct,
                latest.Wrong,
                latest.Blank,
                latest.Voided,
                latest.Subjects,
            },
        });
    }

    private sealed record TopicProgress(
        [property: JsonIgnore] string Slug,
        string SubjectName,
        string Name,
        int Available,
        int Answered,
        int Correct,
        decimal? AccuracyPercent);
}

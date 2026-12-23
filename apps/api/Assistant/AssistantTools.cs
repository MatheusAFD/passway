using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Passway.Api.MockExams;
using Passway.Api.Practice;
using Passway.Api.StudyGoals;
using Passway.Api.StudyPlans;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain;
using Passway.Domain.Exams;
using static Passway.Api.Assistant.ToolAnswer;

namespace Passway.Api.Assistant;

internal sealed class AssistantTools(
    AppDbContext db,
    StudyPlanService studyPlans,
    MockExamService mockExams,
    PastConversations pastConversations,
    TimeProvider clock)
{
    private const string ExamNoticeParameter = "exam_notice";

    private const string TopicParameter = "topic";

    private const string OnlyWrongParameter = "only_wrong";

    private const string SkipParameter = "skip";

    private const string SearchParameter = "search";

    private const int MaxQuestions = 3;

    private const int MaxMockExams = 5;

    private const int MaxWeakTopics = 5;

    private static readonly TutorToolParameter ExamNotice = new(
        ExamNoticeParameter,
        "string",
        "Nome do edital, como a pessoa disse. Sem isso, a consulta vale para todos os editais dela.");

    public IReadOnlyList<TutorTool> CreateFor(Guid userId, IReadOnlyList<StudiedNotice> notices) =>
    [
        new(
            "get_exam_notice",
            "Editais para os quais a pessoa estuda: nome, banca, data da prova, dias que faltam, nota mínima e o peso "
                + "de cada matéria. Use para falar da prova ou do que mais vale pontos.",
            TutorSource.ExamNotice,
            [ExamNotice],
            (input, cancellationToken) => AnswerAboutAsync(
                notices,
                input,
                asked => GetExamNoticesAsync(asked, cancellationToken))),
        new(
            "get_progress",
            "Acertos da pessoa nas questões de prática e de simulado, pela última resposta em cada questão. Sem "
                + "topic, traz o total geral, em que uma questão de dois editais conta uma vez, o total e as matérias "
                + "de cada edital e os assuntos mais fracos. Com topic, detalha os assuntos.",
            TutorSource.Progress,
            [
                ExamNotice,
                new(TopicParameter, "string", "Matéria ou assunto, como \"Direito Administrativo\" ou \"crase\"."),
            ],
            (input, cancellationToken) => AnswerAboutAsync(
                notices,
                input,
                asked => GetProgressAsync(userId, asked, input, cancellationToken))),
        new(
            "get_study_week",
            "Sessões de estudo desta semana, que é uma só para todos os editais, com dia, horário, assunto, os "
                + "editais em que ele cai e se já foram feitas. Diz também a data de hoje e os dias de folga. Use para "
                + "\"o que estudo hoje\" e para falar do plano. Com exam_notice, ficam de fora as revisões, que valem "
                + "para todos.",
            TutorSource.StudyWeek,
            [ExamNotice],
            (input, cancellationToken) => AnswerAboutAsync(
                notices,
                input,
                asked => GetStudyWeekAsync(userId, notices, asked, cancellationToken))),
        new(
            "get_answered_questions",
            $"Questões que a pessoa já respondeu, da mais recente para a mais antiga, até {MaxQuestions} por vez, com "
                + "enunciado, gabarito oficial, a resposta dela e os editais em que o assunto cai. Use para explicar "
                + "erros.",
            TutorSource.Questions,
            [
                ExamNotice,
                new(TopicParameter, "string", "Matéria ou assunto. Sem isso, traz de todos."),
                new(OnlyWrongParameter, "boolean", "true traz só as erradas e é o padrão. false traz todas."),
                new(SkipParameter, "integer", "Quantas pular, para ver as seguintes."),
            ],
            (input, cancellationToken) => AnswerAboutAsync(
                notices,
                input,
                asked => GetAnsweredQuestionsAsync(userId, asked, input, cancellationToken))),
        new(
            "get_mock_exams",
            $"Últimos {MaxMockExams} simulados entregues, com o edital e a nota de cada um, e o desempenho por matéria "
                + "do mais recente. Sem exam_notice, inclui os de editais que a pessoa deixou de estudar.",
            TutorSource.MockExams,
            [ExamNotice],
            (input, cancellationToken) => AnswerAboutAsync(
                notices,
                input,
                asked => GetMockExamsAsync(
                    userId,
                    input.GetString(ExamNoticeParameter) is null ? null : asked,
                    cancellationToken))),
        new(
            "get_past_conversations",
            "Conversas que a pessoa já teve neste app, com o assistente e sobre questões. Sem search, traz quantas "
                + "foram, quantas mensagens ela mandou, a data da primeira e as anteriores a esta, da mais recente "
                + $"para a mais antiga, até {PastConversations.MaxConversations} por vez, com data, como começou e o "
                + "assunto da questão. Com search, traz as trocas de mensagens que falam disso, da mais recente para "
                + $"a mais antiga, até {PastConversations.MaxExchanges} por vez, com data, mensagem e resposta, "
                + $"cortada em {PastConversations.MaxReplyLength} caracteres quando isReplyCut é true. Use quando ela "
                + "falar de algo já conversado ou perguntar quantas conversas teve.",
            TutorSource.Conversations,
            [
                new(
                    SearchParameter,
                    "string",
                    "Uma ou duas palavras do que foi conversado, como \"crase\". Todas precisam aparecer."),
                new(SkipParameter, "integer", "Quantas pular, para ver as seguintes."),
            ],
            (input, cancellationToken) => pastConversations.AnswerAsync(
                userId,
                TextSearch.GetWords(input.GetString(SearchParameter)),
                GetSkip(input),
                cancellationToken)),
    ];

    private static int GetSkip(TutorToolInput input) => Math.Max(0, input.GetInt32(SkipParameter) ?? 0);

    private static Task<string> AnswerAboutAsync(
        IReadOnlyList<StudiedNotice> notices,
        TutorToolInput input,
        Func<IReadOnlyList<StudiedNotice>, Task<string>> answerAsync)
    {
        var wanted = input.GetString(ExamNoticeParameter);
        IReadOnlyList<StudiedNotice> asked =
            wanted is null ? notices : [.. notices.Where(notice => notice.Name.IsAbout(wanted))];
        return asked.Count == 0 ? Task.FromResult(ExplainUnknownNotice(notices)) : answerAsync(asked);
    }

    private static string ExplainUnknownNotice(IReadOnlyList<StudiedNotice> notices) => Serialize(new
    {
        message = "A pessoa não estuda para esse edital.",
        examNotices = GetNames(notices),
    });

    private static IReadOnlyList<string> GetNames(IEnumerable<StudiedNotice> notices) =>
        [.. notices.Select(notice => notice.Name)];

    private static string JoinNames(IEnumerable<StudiedNotice> notices) => string.Join(", ", GetNames(notices));

    private static List<TopicProgress> FindTopics(IReadOnlyList<NoticeProgress> progress, string? wanted) =>
    [
        .. TopicProgress.Merge(progress).Where(topic => wanted is null
            || topic.SubjectName.IsAbout(wanted)
            || topic.Name.IsAbout(wanted)),
    ];

    private static string ExplainUnknownTopic(IReadOnlyList<NoticeProgress> progress) => Serialize(new
    {
        message = "Esse assunto não está nestes editais.",
        examNotices = progress.Select(notice => new
        {
            name = notice.ExamNotice,
            subjects = notice.Subjects.Select(subject => subject.Name),
        }),
    });

    private async Task<string> GetExamNoticesAsync(
        IReadOnlyList<StudiedNotice> asked,
        CancellationToken cancellationToken)
    {
        var ids = asked.GetIds();
        var notices = await db.ExamNotices
            .AsNoTracking()
            .Include(notice => notice.Subjects.OrderBy(subject => subject.Position))
            .Where(notice => ids.Contains(notice.Id))
            .ToDictionaryAsync(notice => notice.Id, cancellationToken);
        var today = clock.GetSaoPauloToday();

        return Serialize(new
        {
            today,
            examNotices = asked.Select(studied => Describe(notices[studied.Id], studied, today)),
        });
    }

    private static object Describe(ExamNotice notice, StudiedNotice studied, DateOnly today)
    {
        var shares = ExamShare.Calculate(
            [.. notice.Subjects.Select(subject => new SubjectWeight(subject.Weight, subject.QuestionCount))]);

        return new
        {
            notice.Name,
            notice.Organization,
            notice.Board,
            studied.ExamDate,
            studied.HasExamPassed,
            daysLeft = studied.UpcomingExamDate?.DayNumber - today.DayNumber,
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
        };
    }

    private async Task<List<NoticeProgress>> GetNoticeProgressAsync(
        Guid userId,
        IReadOnlyList<StudiedNotice> asked,
        CancellationToken cancellationToken)
    {
        List<NoticeProgress> progress = [];
        foreach (var notice in asked)
        {
            progress.Add(new NoticeProgress(
                notice.Name,
                await PracticeQueries.GetProgressAsync(db, [notice.Id], userId, cancellationToken)));
        }

        return progress;
    }

    private async Task<string> GetProgressAsync(
        Guid userId,
        IReadOnlyList<StudiedNotice> asked,
        TutorToolInput input,
        CancellationToken cancellationToken)
    {
        var progress = await GetNoticeProgressAsync(userId, asked, cancellationToken);
        var wanted = input.GetString(TopicParameter);
        var topics = FindTopics(progress, wanted);
        if (wanted is not null)
        {
            return topics.Count == 0 ? ExplainUnknownTopic(progress) : Serialize(new { topics });
        }

        return Serialize(new
        {
            overall = DescribeOverall(asked, topics),
            byExamNotice = progress.Select(DescribeNotice),
            weakestTopics = topics
                .Where(topic => topic.Correct < topic.Answered)
                .OrderBy(topic => topic.AccuracyPercent)
                .ThenByDescending(topic => topic.Answered)
                .Take(MaxWeakTopics),
        });
    }

    private static object DescribeOverall(IReadOnlyList<StudiedNotice> asked, List<TopicProgress> topics)
    {
        var answered = topics.Sum(topic => topic.Answered);
        var correct = topics.Sum(topic => topic.Correct);
        return new
        {
            examNotices = GetNames(asked),
            available = topics.Sum(topic => topic.Available),
            answered,
            correct,
            accuracyPercent = Percent.Of(correct, answered),
            topicsNotStarted = topics.Count(topic => topic is { Available: > 0, Answered: 0 }),
        };
    }

    private static object DescribeNotice(NoticeProgress notice)
    {
        var answered = notice.Subjects.Sum(subject => subject.Answered);
        var correct = notice.Subjects.Sum(subject => subject.Correct);
        return new
        {
            notice.ExamNotice,
            available = notice.Subjects.Sum(subject => subject.Available),
            answered,
            correct,
            accuracyPercent = Percent.Of(correct, answered),
            subjects = notice.Subjects.Select(subject => new
            {
                subject.Name,
                subject.Available,
                subject.Answered,
                subject.Correct,
                accuracyPercent = Percent.Of(subject.Correct, subject.Answered),
            }),
        };
    }

    private async Task<string> GetStudyWeekAsync(
        Guid userId,
        IReadOnlyList<StudiedNotice> notices,
        IReadOnlyList<StudiedNotice> asked,
        CancellationToken cancellationToken)
    {
        var planned = await studyPlans.GetPlannedSessionsAsync(userId, cancellationToken);
        if (planned.Count == 0)
        {
            return Explain(
                "Não há sessões montadas para esta semana. "
                    + "A página Sua semana monta o plano ao ser aberta.");
        }

        List<StudySessionResponse> sessions =
        [
            .. planned.Where(session => asked.Count == notices.Count || FindNoticesOf(session, asked).Count > 0),
        ];
        if (sessions.Count == 0)
        {
            return Explain($"Nenhuma sessão desta semana é de: {JoinNames(asked)}.");
        }

        var today = clock.GetSaoPauloToday();
        var daysOff = await studyPlans.GetDaysOffAsync(userId, cancellationToken);
        return Serialize(new
        {
            today,
            todayIs = today.DayOfWeek,
            daysOff,
            sessions = sessions.Select(session => new
            {
                session.Date,
                session.Date.DayOfWeek,
                session.StartsAt,
                session.EndsAt,
                session.Kind,
                examNotices = GetNames(FindNoticesOf(session, notices)),
                session.SubjectName,
                session.TopicName,
                session.ReadingMinutes,
                session.QuestionCount,
                session.OutsideTopicCount,
                status = GetStatus(session, daysOff, today),
            }),
        });
    }

    private static List<StudiedNotice> FindNoticesOf(
        StudySessionResponse session,
        IReadOnlyList<StudiedNotice> notices) =>
        [.. notices.Where(notice => session.ExamNoticeSlugs.Contains(notice.Slug))];

    private static string GetStatus(StudySessionResponse session, IReadOnlyList<DateOnly> daysOff, DateOnly today)
    {
        if (session.IsCompleted)
        {
            return "done";
        }

        if (session.Date >= today)
        {
            return "pending";
        }

        return daysOff.Contains(session.Date) ? "dayOff" : "missed";
    }

    private async Task<string> GetAnsweredQuestionsAsync(
        Guid userId,
        IReadOnlyList<StudiedNotice> asked,
        TutorToolInput input,
        CancellationToken cancellationToken)
    {
        var progress = await GetNoticeProgressAsync(userId, asked, cancellationToken);
        var wanted = input.GetString(TopicParameter);
        var topics = FindTopics(progress, wanted);
        if (wanted is not null && topics.Count == 0)
        {
            return ExplainUnknownTopic(progress);
        }

        var noticesByTopic = topics.ToDictionary(topic => topic.Slug, topic => topic.ExamNotices);
        var slugs = noticesByTopic.Keys.ToList();
        var attempts = PracticeQueries.AvailableQuestions(db, asked.GetIds())
            .Where(question => slugs.Contains(question.Topic.Slug))
            .WithLastChoice(userId)
            .Where(attempt => attempt.LastChoice != null);
        if (input.GetBoolean(OnlyWrongParameter) ?? true)
        {
            attempts = attempts.Where(attempt => attempt.LastChoice != attempt.Question.CorrectChoice);
        }

        var total = await attempts.CountAsync(cancellationToken);
        var questions = await attempts
            .OrderByDescending(attempt => attempt.Question.Answers
                .Where(answer => answer.UserId == userId)
                .Max(answer => answer.AnsweredAt))
            .ThenBy(attempt => attempt.Question.Id)
            .Skip(GetSkip(input))
            .Take(MaxQuestions)
            .Select(attempt => new AnsweredQuestion(
                attempt.Question.Topic.Slug,
                attempt.Question.Topic.Subject.Name,
                attempt.Question.Topic.Name,
                attempt.Question.Exam.Board,
                attempt.Question.Exam.Year,
                attempt.Question.Type,
                attempt.Question.Passage!.Text,
                attempt.Question.Command,
                attempt.Question.Statement,
                attempt.Question.Options
                    .OrderBy(option => option.Letter)
                    .Select(option => new PracticeOptionResponse(option.Letter, option.Text))
                    .ToList(),
                attempt.Question.CorrectChoice!,
                attempt.LastChoice!))
            .ToListAsync(cancellationToken);

        return Serialize(new
        {
            examNotices = GetNames(asked),
            total,
            choices = "C = Certo, E = Errado",
            questions = questions.Select(question => question with
            {
                ExamNotices = noticesByTopic[question.TopicSlug],
            }),
        });
    }

    private async Task<string> GetMockExamsAsync(
        Guid userId,
        IReadOnlyList<StudiedNotice>? asked,
        CancellationToken cancellationToken)
    {
        var past = await mockExams.GetPastAsync(userId, asked?.GetIds(), cancellationToken);
        if (past.Count == 0)
        {
            return Explain(asked is null
                ? "A pessoa ainda não entregou nenhum simulado."
                : $"A pessoa ainda não entregou nenhum simulado de: {JoinNames(asked)}.");
        }

        var (latest, _) = await mockExams.GetResultAsync(userId, past[0].Id, cancellationToken);
        return Serialize(new
        {
            total = past.Count,
            totalByExamNotice = past
                .GroupBy(mockExam => mockExam.Name)
                .Select(sameNotice => new { examNotice = sameNotice.Key, total = sameNotice.Count() }),
            mockExams = past.Take(MaxMockExams).Select(mockExam => new
            {
                examNotice = mockExam.Name,
                mockExam.Kind,
                date = DateOnly.FromDateTime(mockExam.StartedAt.ToSaoPaulo()),
                mockExam.QuestionCount,
                mockExam.Points,
                mockExam.MaxPoints,
                scorePercent = Percent.Of(mockExam.Points, mockExam.MaxPoints),
            }),
            latest = new
            {
                examNotice = latest!.Name,
                latest.MinutesSpent,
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

    private sealed record AnsweredQuestion(
        [property: JsonIgnore] string TopicSlug,
        string Subject,
        string Topic,
        string Board,
        int Year,
        QuestionType Type,
        string? Passage,
        string? Command,
        string Statement,
        IReadOnlyList<PracticeOptionResponse> Options,
        string CorrectChoice,
        string PersonChoice)
    {
        public IReadOnlyList<string> ExamNotices { get; init; } = [];
    }
}

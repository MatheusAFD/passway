using Microsoft.EntityFrameworkCore;
using Passway.Api.Practice;
using Passway.Api.StudyGoals;
using Passway.Api.StudyPlans;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.Exams;
using Passway.Domain.MockExams;

namespace Passway.Api.MockExams;

internal sealed class MockExamService(AppDbContext db, TimeProvider clock)
{
    private static readonly int[] ShortExamSizes = [30, 60];

    public async Task<(MockExamOptionsResponse? Options, MockExamError? Error)> GetOptionsAsync(
        Guid userId,
        string? examNoticeSlug,
        CancellationToken cancellationToken)
    {
        var (chosenNotice, error) = await GetChosenNoticeAsync(userId, examNoticeSlug, cancellationToken);
        if (chosenNotice is null)
        {
            return (null, error);
        }

        var studiedIds = db.StudyGoals.Where(goal => goal.UserId == userId).Select(goal => goal.ExamNoticeId);
        var fullExams = await db.ExamNotices
            .VisibleTo(userId)
            .Where(notice => notice.Parts.Count > 0)
            .OrderByDescending(notice => notice.Id == chosenNotice.Id)
            .ThenByDescending(notice => studiedIds.Contains(notice.Id))
            .ThenByDescending(notice => notice.Year)
            .ThenBy(notice => notice.Name)
            .Select(notice => new FullExamOptionResponse(
                notice.Slug,
                notice.Name,
                studiedIds.Contains(notice.Id),
                notice.Parts.SelectMany(part => part.Exam.Questions).Count(question => question.UnusableReason == null),
                notice.Parts.SelectMany(part => part.Exam.Questions).Count(question => question.UnusableReason != null),
                notice.ExamDurationMinutes,
                notice.OfficialExamDurationMinutes,
                notice.WrongAnswerPenalty,
                notice.Parts
                    .SelectMany(part => part.Exam.Questions)
                    .Count(question => question.Answers.Any(answer => answer.UserId == userId))))
            .ToListAsync(cancellationToken);
        var openMockExam = await db.MockExams
            .Where(mockExam => mockExam.UserId == userId && mockExam.SubmittedAt == null)
            .Select(mockExam => new
            {
                mockExam.Id,
                mockExam.ExamNotice.Name,
                mockExam.Kind,
                mockExam.Questions.Count,
                mockExam.EndsAt,
            })
            .SingleOrDefaultAsync(cancellationToken);
        var subjects = await GetSubjectsAsync(chosenNotice, userId, cancellationToken);

        return (
            new MockExamOptionsResponse(
                chosenNotice.Slug,
                chosenNotice.Name,
                chosenNotice.Board,
                chosenNotice.WrongAnswerPenalty,
                fullExams,
                GetShortExams(chosenNotice, subjects),
                openMockExam is null
                    ? null
                    : new OpenMockExamResponse(
                        openMockExam.Id,
                        openMockExam.Name,
                        openMockExam.Kind,
                        openMockExam.Count,
                        GetSecondsLeft(openMockExam.EndsAt)),
                await GetPastAsync(userId, examNoticeIds: null, cancellationToken)),
            null);
    }

    public async Task<(Guid Id, MockExamError? Error)> StartFullExamAsync(
        Guid userId,
        string? examNoticeSlug,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var rules = await db.ExamNotices
            .VisibleTo(userId)
            .Where(notice => notice.Slug == examNoticeSlug && notice.Parts.Count > 0)
            .Select(notice => new Rules(notice.Id, notice.ExamDurationMinutes, notice.WrongAnswerPenalty))
            .SingleOrDefaultAsync(cancellationToken);
        if (rules is null)
        {
            return (default, MockExamError.NotFound);
        }

        if (!await TryCloseOpenAsync(userId, cancellationToken))
        {
            return (default, MockExamError.AlreadyOpen);
        }

        var questions = await db.ExamNotices
            .Where(notice => notice.Id == rules.ExamNoticeId)
            .SelectMany(notice => notice.Parts)
            .SelectMany(part => part.Exam.Questions, (part, question) => new { Part = part, Question = question })
            .Where(partQuestion => partQuestion.Question.UnusableReason == null)
            .OrderBy(partQuestion => partQuestion.Part.Position)
            .ThenBy(partQuestion => partQuestion.Question.Number)
            .Select(partQuestion => new DrawnQuestion(partQuestion.Question.Id, partQuestion.Part.PointsPerQuestion))
            .ToListAsync(cancellationToken);

        var id = await AddAsync(userId, MockExamKind.FullExam, rules, questions, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (id, null);
    }

    public async Task<(Guid Id, MockExamError? Error)> StartShortExamAsync(
        Guid userId,
        string? examNoticeSlug,
        int? size,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var (notice, error) = await GetChosenNoticeAsync(userId, examNoticeSlug, cancellationToken);
        if (notice is null)
        {
            return (default, error);
        }

        if (!await TryCloseOpenAsync(userId, cancellationToken))
        {
            return (default, MockExamError.AlreadyOpen);
        }

        var subjects = await GetSubjectsAsync(notice, userId, cancellationToken);
        var option = GetShortExams(notice, subjects).SingleOrDefault(option => option.QuestionCount == size);
        if (option is null)
        {
            return (default, MockExamError.InvalidSize);
        }

        var drawnIdsBySubject = MockExamDraw.Draw(
            option.QuestionCount,
            [.. subjects.Select(subject => new SubjectCandidates(subject.QuestionCount, subject.Questions))],
            Random.Shared);
        List<DrawnQuestion> questions =
        [
            .. subjects.SelectMany((subject, index) => subject.Questions
                .Where(question => drawnIdsBySubject[index].Contains(question.Id))
                .Select(question => new DrawnQuestion(question.Id, subject.Weight))),
        ];

        var id = await AddAsync(
            userId,
            MockExamKind.ShortExam,
            new Rules(notice.Id, option.DurationMinutes, notice.WrongAnswerPenalty),
            questions,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (id, null);
    }

    public async Task<(MockExamResponse? MockExam, MockExamError? Error)> GetAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var mockExam = await FindWithNoticeAsync(userId, id, cancellationToken);
        if (mockExam is null)
        {
            return (null, MockExamError.NotFound);
        }

        if (mockExam.SubmittedAt is not null)
        {
            return (null, MockExamError.Finished);
        }

        var questions = await GetQuestionsOf(id)
            .Select(mockExamQuestion => new MockExamQuestionResponse(
                mockExamQuestion.Position,
                mockExamQuestion.Question.Topic.Subject.Name,
                mockExamQuestion.Question.Type,
                mockExamQuestion.Question.PassageId,
                mockExamQuestion.Question.Command,
                mockExamQuestion.Question.Statement,
                mockExamQuestion.Question.Options
                    .OrderBy(option => option.Letter)
                    .Select(option => new PracticeOptionResponse(option.Letter, option.Text))
                    .ToList(),
                mockExamQuestion.Choice))
            .ToListAsync(cancellationToken);

        return (
            new MockExamResponse(
                id,
                mockExam.ExamNotice.Name,
                mockExam.Kind,
                GetSecondsLeft(mockExam.EndsAt),
                await GetPassagesAsync(id, cancellationToken),
                questions),
            null);
    }

    public async Task<MockExamError?> SetChoiceAsync(
        Guid userId,
        Guid id,
        int position,
        string? choice,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var mockExam = await FindAsync(userId, id, cancellationToken);
        var mockExamQuestion = await db.MockExams
            .Where(mockExam => mockExam.Id == id && mockExam.UserId == userId)
            .SelectMany(mockExam => mockExam.Questions)
            .Include(mockExamQuestion => mockExamQuestion.Question.Options)
            .SingleOrDefaultAsync(mockExamQuestion => mockExamQuestion.Position == position, cancellationToken);
        if (mockExam is null || mockExamQuestion is null)
        {
            return MockExamError.NotFound;
        }

        if (!IsRunning(mockExam))
        {
            return MockExamError.Finished;
        }

        var question = mockExamQuestion.Question;
        string[] letters = [.. question.Options.Select(option => option.Letter)];
        if (choice is not null && !QuestionChoices.For(question.Type, letters).Contains(choice))
        {
            return MockExamError.InvalidChoice;
        }

        if (mockExamQuestion.Choice == choice)
        {
            return null;
        }

        mockExamQuestion.Choice = choice;
        mockExamQuestion.ChosenAt = choice is null ? null : clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    public async Task<MockExamError?> SubmitAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var mockExam = await FindAsync(userId, id, cancellationToken);
        if (mockExam is null)
        {
            return MockExamError.NotFound;
        }

        if (mockExam.SubmittedAt is null)
        {
            await SubmitAsync(mockExam, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return null;
    }

    public async Task<MockExamError?> DiscardAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var mockExam = await FindAsync(userId, id, cancellationToken);
        if (mockExam is null)
        {
            return MockExamError.NotFound;
        }

        if (!IsRunning(mockExam))
        {
            return MockExamError.Finished;
        }

        db.MockExams.Remove(mockExam);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    public async Task<(MockExamResultResponse? Result, MockExamError? Error)> GetResultAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var mockExam = await FindWithNoticeAsync(userId, id, cancellationToken);
        if (mockExam is null)
        {
            return (null, MockExamError.NotFound);
        }

        if (mockExam.SubmittedAt is not { } submittedAt)
        {
            return (null, MockExamError.NotSubmitted);
        }

        var questions = await GetQuestionResultsAsync(id, cancellationToken);
        var isFullExam = mockExam.Kind == MockExamKind.FullExam;
        var score = Score(questions, mockExam.WrongAnswerPenalty);
        var minimumPoints = isFullExam ? mockExam.ExamNotice.MinimumScore : null;
        var parts = isFullExam ? await GetPartResultsAsync(mockExam, questions, cancellationToken) : [];

        return (
            new MockExamResultResponse(
                id,
                mockExam.ExamNotice.Name,
                mockExam.Kind,
                mockExam.StartedAt,
                (int)Math.Ceiling((submittedAt - mockExam.StartedAt).TotalMinutes),
                mockExam.WrongAnswerPenalty,
                score.Points,
                score.MaxPoints,
                minimumPoints,
                ReachedMinimum(score, minimumPoints, parts),
                score.Correct,
                score.Wrong,
                score.Blank,
                score.Voided,
                parts,
                GetSubjectResults(questions, mockExam.WrongAnswerPenalty),
                await GetPassagesAsync(id, cancellationToken),
                [.. questions.Select(ToResponse)]),
            null);
    }

    public async Task<List<PastMockExamResponse>> GetPastAsync(
        Guid userId,
        IReadOnlyList<Guid>? examNoticeIds,
        CancellationToken cancellationToken)
    {
        var pastMockExams = await db.MockExams
            .Where(mockExam => mockExam.UserId == userId && mockExam.SubmittedAt != null)
            .Where(mockExam => examNoticeIds == null || examNoticeIds.Contains(mockExam.ExamNoticeId))
            .OrderByDescending(mockExam => mockExam.StartedAt)
            .Select(mockExam => new
            {
                mockExam.Id,
                mockExam.ExamNotice.Name,
                mockExam.Kind,
                mockExam.StartedAt,
                mockExam.WrongAnswerPenalty,
                Questions = mockExam.Questions
                    .Select(mockExamQuestion => new ScoredQuestion(
                        mockExamQuestion.Points,
                        mockExamQuestion.Choice,
                        mockExamQuestion.Question.CorrectChoice,
                        mockExamQuestion.Question.IsVoided))
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        return [.. pastMockExams.Select(mockExam =>
        {
            var score = MockExamScore.Calculate(mockExam.Questions, mockExam.WrongAnswerPenalty);
            return new PastMockExamResponse(
                mockExam.Id,
                mockExam.Name,
                mockExam.Kind,
                mockExam.StartedAt,
                mockExam.Questions.Count,
                score.Points,
                score.MaxPoints);
        })];
    }

    public Task<bool> IsAnyRunningAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return db.MockExams.AnyAsync(
            mockExam => mockExam.UserId == userId && mockExam.SubmittedAt == null && now < mockExam.EndsAt,
            cancellationToken);
    }

    private async Task<bool> TryCloseOpenAsync(Guid userId, CancellationToken cancellationToken)
    {
        var openMockExam = await db.MockExams.SingleOrDefaultAsync(
            mockExam => mockExam.UserId == userId && mockExam.SubmittedAt == null,
            cancellationToken);
        if (openMockExam is null)
        {
            return true;
        }

        if (IsRunning(openMockExam))
        {
            return false;
        }

        await SubmitAsync(openMockExam, cancellationToken);
        return true;
    }

    private async Task<Guid> AddAsync(
        Guid userId,
        MockExamKind kind,
        Rules rules,
        List<DrawnQuestion> questions,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var mockExam = new MockExam
        {
            UserId = userId,
            ExamNoticeId = rules.ExamNoticeId,
            Kind = kind,
            StartedAt = now,
            EndsAt = now.AddMinutes(rules.DurationMinutes),
            WrongAnswerPenalty = rules.WrongAnswerPenalty,
            Questions =
            [
                .. questions.Select((question, index) => new MockExamQuestion
                {
                    Position = index + 1,
                    QuestionId = question.Id,
                    Points = question.Points,
                }),
            ],
        };
        db.MockExams.Add(mockExam);
        await db.SaveChangesAsync(cancellationToken);
        return mockExam.Id;
    }

    private async Task SubmitAsync(MockExam mockExam, CancellationToken cancellationToken)
    {
        var answeredQuestions = await GetQuestionsOf(mockExam.Id)
            .Where(mockExamQuestion => mockExamQuestion.Choice != null && !mockExamQuestion.Question.IsVoided)
            .ToListAsync(cancellationToken);
        db.Answers.AddRange(answeredQuestions.Select(mockExamQuestion => new Answer
        {
            UserId = mockExam.UserId,
            QuestionId = mockExamQuestion.QuestionId,
            Choice = mockExamQuestion.Choice!,
            AnsweredAt = mockExamQuestion.ChosenAt!.Value,
        }));

        var now = clock.GetUtcNow();
        mockExam.SubmittedAt = now < mockExam.EndsAt ? now : mockExam.EndsAt;
        await db.SaveChangesAsync(cancellationToken);
        await db.CompleteAnsweredSessionsAsync(
            mockExam.UserId,
            [.. answeredQuestions.Select(mockExamQuestion => mockExamQuestion.QuestionId)],
            now,
            cancellationToken);
    }

    private Task<MockExam?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.MockExams.SingleOrDefaultAsync(
            mockExam => mockExam.Id == id && mockExam.UserId == userId,
            cancellationToken);

    private Task<MockExam?> FindWithNoticeAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.MockExams
            .AsNoTracking()
            .Include(mockExam => mockExam.ExamNotice)
            .SingleOrDefaultAsync(mockExam => mockExam.Id == id && mockExam.UserId == userId, cancellationToken);

    private IQueryable<MockExamQuestion> GetQuestionsOf(Guid id) =>
        db.Set<MockExamQuestion>()
            .AsNoTracking()
            .Where(mockExamQuestion => mockExamQuestion.MockExamId == id)
            .OrderBy(mockExamQuestion => mockExamQuestion.Position);

    private Task<List<MockExamPassageResponse>> GetPassagesAsync(Guid id, CancellationToken cancellationToken) =>
        GetQuestionsOf(id)
            .Where(mockExamQuestion => mockExamQuestion.Question.Passage != null)
            .Select(mockExamQuestion => mockExamQuestion.Question.Passage!)
            .Select(passage => new MockExamPassageResponse(passage.Id, passage.Text))
            .Distinct()
            .ToListAsync(cancellationToken);

    private Task<List<QuestionResult>> GetQuestionResultsAsync(Guid id, CancellationToken cancellationToken) =>
        GetQuestionsOf(id)
            .Select(mockExamQuestion => new QuestionResult(
                mockExamQuestion,
                mockExamQuestion.Question,
                mockExamQuestion.Question.Exam,
                mockExamQuestion.Question.Topic.Subject.Name,
                mockExamQuestion.Question.Topic.Name,
                mockExamQuestion.Question.Options
                    .OrderBy(option => option.Letter)
                    .Select(option => new PracticeOptionResponse(option.Letter, option.Text))
                    .ToList()))
            .ToListAsync(cancellationToken);

    private async Task<List<MockExamPartResultResponse>> GetPartResultsAsync(
        MockExam mockExam,
        List<QuestionResult> questions,
        CancellationToken cancellationToken)
    {
        var parts = await db.Set<ExamNoticePart>()
            .AsNoTracking()
            .Where(part => part.ExamNoticeId == mockExam.ExamNoticeId)
            .OrderBy(part => part.Position)
            .ToListAsync(cancellationToken);

        return [.. parts.Select(part =>
        {
            var score = Score(
                questions.Where(question => question.Question.ExamId == part.ExamId),
                mockExam.WrongAnswerPenalty);
            return new MockExamPartResultResponse(part.Name, score.Points, score.MaxPoints, part.MinimumScore);
        })];
    }

    private static List<MockExamSubjectResultResponse> GetSubjectResults(
        List<QuestionResult> questions,
        decimal wrongAnswerPenalty) =>
    [
        .. questions.GroupBy(question => question.SubjectName).Select(subjectQuestions =>
        {
            var score = Score(subjectQuestions, wrongAnswerPenalty);
            return new MockExamSubjectResultResponse(
                subjectQuestions.Key,
                score.Correct,
                score.Wrong,
                score.Blank,
                score.Voided);
        }),
    ];

    private static MockExamScore Score(IEnumerable<QuestionResult> questions, decimal wrongAnswerPenalty) =>
        MockExamScore.Calculate([.. questions.Select(question => question.Scored)], wrongAnswerPenalty);

    private static MockExamQuestionResultResponse ToResponse(QuestionResult result) => new(
        result.MockExamQuestion.Position,
        result.Exam.Board,
        result.Exam.Organization,
        result.Exam.Year,
        result.Question.Number,
        result.Exam.SourceUrl,
        result.SubjectName,
        result.TopicName,
        result.Question.Type,
        result.Question.PassageId,
        result.Question.Command,
        result.Question.Statement,
        result.Options,
        result.MockExamQuestion.Choice,
        result.Question.CorrectChoice,
        result.Scored.Outcome);

    private async Task<(ChosenNotice? Notice, MockExamError? Error)> GetChosenNoticeAsync(
        Guid userId,
        string? examNoticeSlug,
        CancellationToken cancellationToken)
    {
        var studied = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        if (studied.Count == 0)
        {
            return (null, MockExamError.ExamNoticeRequired);
        }

        var notices = studied.WithSlug(examNoticeSlug);
        if (notices.Count == 0)
        {
            return (null, MockExamError.NotFound);
        }

        var chosenId = notices[0].Id;
        var chosen = await db.ExamNotices
            .Where(notice => notice.Id == chosenId)
            .Select(notice => new ChosenNotice(
                notice.Id,
                notice.Slug,
                notice.Name,
                notice.Board,
                notice.ExamDurationMinutes,
                notice.WrongAnswerPenalty))
            .SingleAsync(cancellationToken);
        return (chosen, null);
    }

    private async Task<List<NoticeSubject>> GetSubjectsAsync(
        ChosenNotice notice,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var questions = await PracticeQueries.AvailableQuestions(db, [notice.Id])
            .Where(question => question.Exam.Board == notice.Board)
            .OrderByNewestExam()
            .Select(question => new
            {
                question.Id,
                question.TopicId,
                LastAnsweredAt = question.Answers
                    .Where(answer => answer.UserId == userId)
                    .Max(answer => (DateTimeOffset?)answer.AnsweredAt),
            })
            .ToListAsync(cancellationToken);
        var subjects = await db.ExamNotices
            .Where(examNotice => examNotice.Id == notice.Id)
            .SelectMany(examNotice => examNotice.Subjects)
            .OrderBy(subject => subject.Position)
            .Select(subject => new
            {
                subject.Name,
                subject.Weight,
                subject.QuestionCount,
                TopicIds = subject.Items.SelectMany(item => item.Topics).Select(topic => topic.Id).ToList(),
            })
            .ToListAsync(cancellationToken);

        var takenIds = new HashSet<Guid>();
        return [.. subjects.Select(subject => new NoticeSubject(
            subject.Name,
            subject.Weight,
            subject.QuestionCount,
            [
                .. questions
                    .Where(question => subject.TopicIds.Contains(question.TopicId) && takenIds.Add(question.Id))
                    .Select(question => new QuestionCandidate(question.Id, question.LastAnsweredAt)),
            ]))];
    }

    private static List<ShortExamOptionResponse> GetShortExams(ChosenNotice notice, List<NoticeSubject> subjects)
    {
        var sizes = GetShortExamSizes(subjects.Sum(subject => subject.Questions.Count));

        return [.. sizes.Select(size => new ShortExamOptionResponse(
            size,
            MockExamPace.GetMinutes(
                size,
                notice.ExamDurationMinutes,
                subjects.Sum(subject => subject.QuestionCount)),
            GetScarceSubjects(size, subjects)))];
    }

    private static int[] GetShortExamSizes(int availableQuestions)
    {
        if (availableQuestions == 0)
        {
            return [];
        }

        int[] sizes = [.. ShortExamSizes.Where(size => size <= availableQuestions)];
        return sizes.Length > 0 ? sizes : [availableQuestions];
    }

    private static List<string> GetScarceSubjects(int size, List<NoticeSubject> subjects)
    {
        var idealQuotas = SubjectQuota.Allocate(
            size,
            [.. subjects.Select(subject => new SubjectSupply(subject.QuestionCount, Available: size))]);

        return
        [
            .. subjects
                .Where((subject, index) => subject.Questions.Count < idealQuotas[index])
                .Select(subject => subject.Name),
        ];
    }

    private static bool? ReachedMinimum(
        MockExamScore score,
        decimal? minimumPoints,
        List<MockExamPartResultResponse> parts)
    {
        if (minimumPoints is null && parts.All(part => part.MinimumPoints is null))
        {
            return null;
        }

        return IsReached(score.Points, minimumPoints)
            && parts.All(part => IsReached(part.Points, part.MinimumPoints));

        static bool IsReached(decimal points, decimal? minimum) => minimum is null || points >= minimum;
    }

    private bool IsRunning(MockExam mockExam) =>
        mockExam.SubmittedAt is null && clock.GetUtcNow() < mockExam.EndsAt;

    private int GetSecondsLeft(DateTimeOffset endsAt) =>
        Math.Max(0, (int)Math.Ceiling((endsAt - clock.GetUtcNow()).TotalSeconds));

    private sealed record ChosenNotice(
        Guid Id,
        string Slug,
        string Name,
        string Board,
        int ExamDurationMinutes,
        decimal WrongAnswerPenalty);

    private sealed record NoticeSubject(
        string Name,
        decimal Weight,
        int QuestionCount,
        IReadOnlyList<QuestionCandidate> Questions);

    private sealed record QuestionResult(
        MockExamQuestion MockExamQuestion,
        Question Question,
        Exam Exam,
        string SubjectName,
        string TopicName,
        List<PracticeOptionResponse> Options)
    {
        public ScoredQuestion Scored { get; } = new(
            MockExamQuestion.Points,
            MockExamQuestion.Choice,
            Question.CorrectChoice,
            Question.IsVoided);
    }

    private sealed record Rules(Guid ExamNoticeId, int DurationMinutes, decimal WrongAnswerPenalty);

    private sealed record DrawnQuestion(Guid Id, decimal Points);
}

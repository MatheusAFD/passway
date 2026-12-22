using Microsoft.EntityFrameworkCore;
using Passway.Api.Practice;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.Exams;
using Passway.Domain.MockExams;

namespace Passway.Api.MockExams;

internal sealed class MockExamService(AppDbContext db, TimeProvider clock)
{
    private static readonly int[] ShortExamSizes = [30, 60];

    public async Task<MockExamOptionsResponse?> GetOptionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var chosen = await GetChosenNoticeAsync(userId, cancellationToken);
        if (chosen is null)
        {
            return null;
        }

        var fullExams = await db.ExamNotices
            .Where(notice => notice.Parts.Count > 0)
            .OrderByDescending(notice => notice.Id == chosen.Id)
            .ThenByDescending(notice => notice.Year)
            .ThenBy(notice => notice.Name)
            .Select(notice => new FullExamOptionResponse(
                notice.Slug,
                notice.Name,
                notice.Id == chosen.Id,
                notice.Parts.SelectMany(part => part.Exam.Questions).Count(question => question.UnusableReason == null),
                notice.Parts.SelectMany(part => part.Exam.Questions).Count(question => question.UnusableReason != null),
                notice.ExamDurationMinutes,
                notice.OfficialExamDurationMinutes,
                notice.WrongAnswerPenalty,
                notice.Parts
                    .SelectMany(part => part.Exam.Questions)
                    .Count(question => question.Answers.Any(answer => answer.UserId == userId))))
            .ToListAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var open = await db.MockExams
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
        var subjects = await GetSubjectsAsync(chosen, userId, cancellationToken);

        return new(
            chosen.Board,
            chosen.WrongAnswerPenalty,
            fullExams,
            GetShortExams(chosen, subjects),
            open is null
                ? null
                : new(open.Id, open.Name, open.Kind, open.Count, GetSecondsLeft(open.EndsAt, now)),
            await GetPastAsync(userId, cancellationToken));
    }

    public async Task<(Guid Id, MockExamError? Error)> StartFullExamAsync(
        Guid userId,
        string? examNoticeSlug,
        CancellationToken cancellationToken)
    {
        var notice = await db.ExamNotices
            .Where(notice => notice.Slug == examNoticeSlug && notice.Parts.Count > 0)
            .Select(notice => new Rules(notice.Id, notice.ExamDurationMinutes, notice.WrongAnswerPenalty))
            .SingleOrDefaultAsync(cancellationToken);
        if (notice is null)
        {
            return (default, MockExamError.NotFound);
        }

        var questions = await db.ExamNotices
            .Where(row => row.Id == notice.ExamNoticeId)
            .SelectMany(row => row.Parts)
            .SelectMany(part => part.Exam.Questions, (part, question) => new { part, question })
            .Where(row => row.question.UnusableReason == null)
            .OrderBy(row => row.part.Position)
            .ThenBy(row => row.question.Number)
            .Select(row => new DrawnQuestion(row.question.Id, row.part.PointsPerQuestion))
            .ToListAsync(cancellationToken);

        return await StartAsync(userId, MockExamKind.FullExam, notice, questions, cancellationToken);
    }

    public async Task<(Guid Id, MockExamError? Error)> StartShortExamAsync(
        Guid userId,
        int? size,
        CancellationToken cancellationToken)
    {
        var notice = await GetChosenNoticeAsync(userId, cancellationToken);
        if (notice is null)
        {
            return (default, MockExamError.ExamNoticeRequired);
        }

        var subjects = await GetSubjectsAsync(notice, userId, cancellationToken);
        var option = GetShortExams(notice, subjects).SingleOrDefault(option => option.QuestionCount == size);
        if (option is null)
        {
            return (default, MockExamError.InvalidSize);
        }

        var drawn = MockExamDraw.Draw(
            option.QuestionCount,
            [.. subjects.Select(subject => new SubjectCandidates(
                subject.QuestionCount,
                [.. subject.Questions.Select(question => new QuestionCandidate(question.Id, question.LastAnsweredAt))]))],
            Random.Shared);
        List<DrawnQuestion> questions =
        [
            .. subjects.Zip(drawn).SelectMany(pair => pair.First.Questions
                .Where(question => pair.Second.Contains(question.Id))
                .Select(question => new DrawnQuestion(question.Id, pair.First.Weight))),
        ];

        return await StartAsync(
            userId,
            MockExamKind.ShortExam,
            new(notice.Id, option.DurationMinutes, notice.WrongAnswerPenalty),
            questions,
            cancellationToken);
    }

    public async Task<(MockExamResponse? MockExam, MockExamError? Error)> GetAsync(
        Guid userId,
        Guid id,
        CancellationToken cancellationToken)
    {
        var mockExam = await FindAsync(userId, id, cancellationToken);
        if (mockExam is null)
        {
            return (null, MockExamError.NotFound);
        }

        if (mockExam.SubmittedAt is not null)
        {
            return (null, MockExamError.Finished);
        }

        var questions = await GetQuestionsOf(id)
            .Select(row => new MockExamQuestionResponse(
                row.Position,
                row.Question.Topic.Subject.Name,
                row.Question.Type,
                row.Question.PassageId,
                row.Question.Command,
                row.Question.Statement,
                row.Question.Options
                    .OrderBy(option => option.Letter)
                    .Select(option => new PracticeOptionResponse(option.Letter, option.Text))
                    .ToList(),
                row.Choice))
            .ToListAsync(cancellationToken);

        return (
            new(
                id,
                mockExam.ExamNotice.Name,
                mockExam.Kind,
                GetSecondsLeft(mockExam.EndsAt, clock.GetUtcNow()),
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
        var question = await db.MockExams
            .Where(row => row.Id == id && row.UserId == userId)
            .SelectMany(row => row.Questions)
            .Include(row => row.Question.Options)
            .SingleOrDefaultAsync(row => row.Position == position, cancellationToken);
        if (mockExam is null || question is null)
        {
            return MockExamError.NotFound;
        }

        if (!IsRunning(mockExam))
        {
            return MockExamError.Finished;
        }

        string[] letters = [.. question.Question.Options.Select(option => option.Letter)];
        if (choice is not null && !QuestionChoices.For(question.Question.Type, letters).Contains(choice))
        {
            return MockExamError.InvalidChoice;
        }

        question.Choice = choice;
        question.ChosenAt = choice is null ? null : clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return null;
    }

    /// <summary>Closes the mock exam. Repeating it changes nothing.</summary>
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
        var mockExam = await FindAsync(userId, id, cancellationToken);
        if (mockExam is null)
        {
            return (null, MockExamError.NotFound);
        }

        if (mockExam.SubmittedAt is not { } submittedAt)
        {
            return (null, MockExamError.NotSubmitted);
        }

        var rows = await GetQuestionsOf(id)
            .Select(row => new
            {
                row.Position,
                row.Points,
                row.Choice,
                row.Question,
                row.Question.Exam,
                Subject = row.Question.Topic.Subject.Name,
                Topic = row.Question.Topic.Name,
                Options = row.Question.Options
                    .OrderBy(option => option.Letter)
                    .Select(option => new PracticeOptionResponse(option.Letter, option.Text))
                    .ToList(),
            })
            .ToListAsync(cancellationToken);
        var questions = rows
            .Select(row => (
                Row: row,
                Scored: new ScoredQuestion(row.Points, row.Choice, row.Question.CorrectChoice, row.Question.IsVoided)))
            .ToList();
        var score = Score(questions.Select(question => question.Scored));
        var isFullExam = mockExam.Kind == MockExamKind.FullExam;
        var noticeParts = isFullExam
            ? await db.Set<ExamNoticePart>()
                .AsNoTracking()
                .Where(part => part.ExamNoticeId == mockExam.ExamNoticeId)
                .OrderBy(part => part.Position)
                .ToListAsync(cancellationToken)
            : [];
        List<MockExamPartResultResponse> parts =
        [
            .. noticeParts.Select(part =>
            {
                var partScore = Score(questions
                    .Where(question => question.Row.Question.ExamId == part.ExamId)
                    .Select(question => question.Scored));
                return new MockExamPartResultResponse(
                    part.Name,
                    partScore.Points,
                    partScore.MaxPoints,
                    part.MinimumScore);
            }),
        ];
        var minimum = isFullExam ? mockExam.ExamNotice.MinimumScore : null;

        return (
            new(
                id,
                mockExam.ExamNotice.Name,
                mockExam.Kind,
                mockExam.StartedAt,
                (int)Math.Ceiling((submittedAt - mockExam.StartedAt).TotalMinutes),
                mockExam.WrongAnswerPenalty,
                score.Points,
                score.MaxPoints,
                minimum,
                ReachedMinimum(score, minimum, parts),
                score.Correct,
                score.Wrong,
                score.Blank,
                score.Voided,
                parts,
                [
                    .. questions.GroupBy(question => question.Row.Subject).Select(group =>
                    {
                        var subjectScore = Score(group.Select(question => question.Scored));
                        return new MockExamSubjectResultResponse(
                            group.Key,
                            subjectScore.Correct,
                            subjectScore.Wrong,
                            subjectScore.Blank,
                            subjectScore.Voided);
                    }),
                ],
                await GetPassagesAsync(id, cancellationToken),
                [
                    .. questions.Select(question => new MockExamQuestionResultResponse(
                        question.Row.Position,
                        question.Row.Exam.Board,
                        question.Row.Exam.Organization,
                        question.Row.Exam.Year,
                        question.Row.Question.Number,
                        question.Row.Exam.SourceUrl,
                        question.Row.Subject,
                        question.Row.Topic,
                        question.Row.Question.Type,
                        question.Row.Question.PassageId,
                        question.Row.Question.Command,
                        question.Row.Question.Statement,
                        question.Row.Options,
                        question.Row.Choice,
                        question.Row.Question.CorrectChoice,
                        question.Scored.Outcome)),
                ]),
            null);

        MockExamScore Score(IEnumerable<ScoredQuestion> scored) =>
            MockExamScore.Calculate([.. scored], mockExam.WrongAnswerPenalty);
    }

    private async Task<(Guid Id, MockExamError? Error)> StartAsync(
        Guid userId,
        MockExamKind kind,
        Rules rules,
        List<DrawnQuestion> questions,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var open = await db.MockExams
            .SingleOrDefaultAsync(row => row.UserId == userId && row.SubmittedAt == null, cancellationToken);
        if (open is not null && IsRunning(open))
        {
            return (default, MockExamError.AlreadyOpen);
        }

        if (open is not null)
        {
            await SubmitAsync(open, cancellationToken);
        }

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
        await transaction.CommitAsync(cancellationToken);
        return (mockExam.Id, null);
    }

    // Choices become ordinary answers, so practice and the study plan need no special case.
    private async Task SubmitAsync(MockExam mockExam, CancellationToken cancellationToken)
    {
        var chosen = await GetQuestionsOf(mockExam.Id)
            .Where(row => row.Choice != null && !row.Question.IsVoided)
            .ToListAsync(cancellationToken);
        db.Answers.AddRange(chosen.Select(row => new Answer
        {
            UserId = mockExam.UserId,
            QuestionId = row.QuestionId,
            Choice = row.Choice!,
            AnsweredAt = row.ChosenAt!.Value,
        }));

        var now = clock.GetUtcNow();
        mockExam.SubmittedAt = now < mockExam.EndsAt ? now : mockExam.EndsAt;
        await db.SaveChangesAsync(cancellationToken);
    }

    private Task<MockExam?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.MockExams
            .Include(mockExam => mockExam.ExamNotice)
            .SingleOrDefaultAsync(mockExam => mockExam.Id == id && mockExam.UserId == userId, cancellationToken);

    private IQueryable<MockExamQuestion> GetQuestionsOf(Guid id) =>
        db.Set<MockExamQuestion>()
            .AsNoTracking()
            .Where(row => row.MockExamId == id)
            .OrderBy(row => row.Position);

    private Task<List<MockExamPassageResponse>> GetPassagesAsync(Guid id, CancellationToken cancellationToken) =>
        GetQuestionsOf(id)
            .Where(row => row.Question.Passage != null)
            .Select(row => row.Question.Passage!)
            .Select(passage => new MockExamPassageResponse(passage.Id, passage.Text))
            .Distinct()
            .ToListAsync(cancellationToken);

    private async Task<List<PastMockExamResponse>> GetPastAsync(Guid userId, CancellationToken cancellationToken)
    {
        var past = await db.MockExams
            .Where(mockExam => mockExam.UserId == userId && mockExam.SubmittedAt != null)
            .OrderByDescending(mockExam => mockExam.StartedAt)
            .Select(mockExam => new
            {
                mockExam.Id,
                mockExam.ExamNotice.Name,
                mockExam.Kind,
                mockExam.StartedAt,
                mockExam.WrongAnswerPenalty,
                Questions = mockExam.Questions
                    .Select(row => new ScoredQuestion(
                        row.Points,
                        row.Choice,
                        row.Question.CorrectChoice,
                        row.Question.IsVoided))
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        return [.. past.Select(mockExam =>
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

    private Task<ChosenNotice?> GetChosenNoticeAsync(Guid userId, CancellationToken cancellationToken) =>
        db.StudyGoals
            .Where(goal => goal.UserId == userId)
            .Select(goal => new ChosenNotice(
                goal.ExamNoticeId,
                goal.ExamNotice.Board,
                goal.ExamNotice.ExamDurationMinutes,
                goal.ExamNotice.WrongAnswerPenalty))
            .SingleOrDefaultAsync(cancellationToken);

    private async Task<List<NoticeSubject>> GetSubjectsAsync(
        ChosenNotice notice,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var questions = await PracticeQueries.AvailableQuestions(db, notice.Id)
            .Where(question => question.Exam.Board == notice.Board)
            .OrderByDescending(question => question.Exam.Year)
            .ThenBy(question => question.Exam.Slug)
            .ThenBy(question => question.Number)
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
            .Where(row => row.Id == notice.Id)
            .SelectMany(row => row.Subjects)
            .OrderBy(subject => subject.Position)
            .Select(subject => new
            {
                subject.Name,
                subject.Weight,
                subject.QuestionCount,
                TopicIds = subject.Items.SelectMany(item => item.Topics).Select(topic => topic.Id).ToList(),
            })
            .ToListAsync(cancellationToken);

        // A topic listed in two subjects counts only for the first, so no question is drawn twice.
        var taken = new HashSet<Guid>();
        return [.. subjects.Select(subject => new NoticeSubject(
            subject.Name,
            subject.Weight,
            subject.QuestionCount,
            [
                .. questions
                    .Where(question => subject.TopicIds.Contains(question.TopicId) && taken.Add(question.Id))
                    .Select(question => new QuestionCandidate(question.Id, question.LastAnsweredAt)),
            ]))];
    }

    private static List<ShortExamOptionResponse> GetShortExams(ChosenNotice notice, List<NoticeSubject> subjects)
    {
        var available = subjects.Sum(subject => subject.Questions.Count);
        int[] sizes = available >= ShortExamSizes[0]
            ? [.. ShortExamSizes.Where(size => size <= available)]
            : [.. new[] { available }.Where(size => size > 0)];

        return [.. sizes.Select(size => new ShortExamOptionResponse(
            size,
            MockExamPace.GetMinutes(
                size,
                notice.ExamDurationMinutes,
                subjects.Sum(subject => subject.QuestionCount)),
            GetScarceSubjects(size, subjects)))];
    }

    private static List<string> GetScarceSubjects(int size, List<NoticeSubject> subjects)
    {
        var ideal = SubjectQuota.Allocate(
            size, [.. subjects.Select(subject => new SubjectSupply(subject.QuestionCount, size))]);

        return
        [
            .. subjects.Zip(ideal)
                .Where(pair => pair.First.Questions.Count < pair.Second)
                .Select(pair => pair.First.Name),
        ];
    }

    private static bool? ReachedMinimum(
        MockExamScore score,
        decimal? minimum,
        List<MockExamPartResultResponse> parts) =>
        minimum is null && parts.All(part => part.MinimumPoints is null)
            ? null
            : score.Points >= (minimum ?? score.Points)
                && parts.All(part => part.Points >= (part.MinimumPoints ?? part.Points));

    private bool IsRunning(MockExam mockExam) =>
        mockExam.SubmittedAt is null && clock.GetUtcNow() < mockExam.EndsAt;

    private static int GetSecondsLeft(DateTimeOffset endsAt, DateTimeOffset now) =>
        Math.Max(0, (int)Math.Ceiling((endsAt - now).TotalSeconds));

    private sealed record ChosenNotice(Guid Id, string Board, int ExamDurationMinutes, decimal WrongAnswerPenalty);

    private sealed record NoticeSubject(
        string Name,
        decimal Weight,
        int QuestionCount,
        IReadOnlyList<QuestionCandidate> Questions);

    private sealed record Rules(Guid ExamNoticeId, int DurationMinutes, decimal WrongAnswerPenalty);

    private sealed record DrawnQuestion(Guid Id, decimal Points);
}

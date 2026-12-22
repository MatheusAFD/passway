using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Passway.Api.Auth;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.Exams;

namespace Passway.Api.Practice;

internal static class PracticeEndpoints
{
    public static void MapPractice(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/practice").WithTags("Practice").RequireAuthorization();

        group.MapGet("/questions/next", GetNextAsync);
        group.MapPost("/answers", AnswerAsync);
        group.MapGet("/progress", GetProgressAsync);
    }

    private static async Task<Results<Ok<PracticeQuestionResponse>, NoContent, NotFound, ProblemHttpResult>> GetNextAsync(
        string? subject,
        string? topic,
        PracticeMode? mode,
        Guid? after,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        var examNotice = await GetChosenExamNoticeAsync(db, userId, cancellationToken);
        if (examNotice is null)
        {
            return ExamNoticeRequired();
        }

        var questions = AvailableQuestions(db, examNotice.Id);
        if (subject is not null)
        {
            questions = questions.Where(question => question.Topic.Subject.Slug == subject);
        }

        if (topic is not null)
        {
            questions = questions.Where(question => question.Topic.Slug == topic);
        }

        if (after is not null)
        {
            var cursor = await db.Questions
                .Where(question => question.Id == after)
                .Select(question => new { question.Exam.Year, question.Exam.Slug, question.Number })
                .SingleOrDefaultAsync(cancellationToken);
            if (cursor is null)
            {
                return TypedResults.NotFound();
            }

#pragma warning disable CA1309 // Runs in the database, and EF Core only translates this overload.
            questions = questions.Where(question =>
                question.Exam.Year < cursor.Year
                || (question.Exam.Year == cursor.Year
                    && (string.Compare(question.Exam.Slug, cursor.Slug) > 0
                        || (question.Exam.Slug == cursor.Slug && question.Number > cursor.Number))));
#pragma warning restore CA1309
        }

        var attempts = WithLastChoice(questions, userId);
        attempts = mode == PracticeMode.Wrong
            ? attempts.Where(attempt => attempt.LastChoice != null && attempt.LastChoice != attempt.Question.CorrectChoice)
            : attempts.Where(attempt => attempt.LastChoice == null);

        var next = await attempts
            .Select(attempt => attempt.Question)
            .OrderByDescending(question => question.Exam.Year)
            .ThenBy(question => question.Exam.Slug)
            .ThenBy(question => question.Number)
            .Select(question => new PracticeQuestionResponse(
                question.Id,
                question.Exam.Board,
                question.Exam.Organization,
                question.Exam.Position,
                question.Exam.Year,
                question.Number,
                question.Exam.SourceUrl,
                question.Topic.Subject.Name,
                question.Topic.Name,
                question.Type,
                question.Passage == null ? null : question.Passage.Text,
                question.Command,
                question.Statement,
                question.Options
                    .OrderBy(option => option.Letter)
                    .Select(option => new PracticeOptionResponse(option.Letter, option.Text))
                    .ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        return next is null ? TypedResults.NoContent() : TypedResults.Ok(next);
    }

    private static async Task<Results<Ok<AnswerResultResponse>, NotFound, ProblemHttpResult>> AnswerAsync(
        SubmitAnswerRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        var examNotice = await GetChosenExamNoticeAsync(db, userId, cancellationToken);
        if (examNotice is null)
        {
            return ExamNoticeRequired();
        }

        var question = await AvailableQuestions(db, examNotice.Id)
            .Where(question => question.Id == request.QuestionId)
            .Select(question => new
            {
                question.Type,
                CorrectChoice = question.CorrectChoice!,
                Letters = question.Options.Select(option => option.Letter).ToList(),
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (question is null)
        {
            return TypedResults.NotFound();
        }

        if (!QuestionChoices.For(question.Type, question.Letters).Contains(request.Choice))
        {
            return TypedResults.Problem(
                "Escolha uma das opções da questão.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        db.Answers.Add(new Answer
        {
            UserId = userId,
            QuestionId = request.QuestionId,
            Choice = request.Choice,
            AnsweredAt = clock.GetUtcNow(),
        });
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(
            new AnswerResultResponse(request.Choice == question.CorrectChoice, question.CorrectChoice));
    }

    private static async Task<Results<Ok<PracticeProgressResponse>, ProblemHttpResult>> GetProgressAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        var examNotice = await GetChosenExamNoticeAsync(db, userId, cancellationToken);
        if (examNotice is null)
        {
            return ExamNoticeRequired();
        }

        var totals = await WithLastChoice(AvailableQuestions(db, examNotice.Id), userId)
            .GroupBy(attempt => attempt.Question.TopicId)
            .Select(group => new
            {
                TopicId = group.Key,
                Available = group.Count(),
                Answered = group.Count(attempt => attempt.LastChoice != null),
                Correct = group.Count(attempt => attempt.LastChoice == attempt.Question.CorrectChoice),
            })
            .ToDictionaryAsync(total => total.TopicId, cancellationToken);

        var topics = await db.ExamNotices
            .Where(notice => notice.Id == examNotice.Id)
            .SelectMany(notice => notice.Subjects)
            .SelectMany(subject => subject.Items, (subject, item) => new { subject.Position, Item = item })
            .SelectMany(row => row.Item.Topics, (row, topic) => new
            {
                SubjectPosition = row.Position,
                ItemPosition = row.Item.Position,
                topic.Id,
                topic.Slug,
                topic.Name,
                SubjectSlug = topic.Subject.Slug,
                SubjectName = topic.Subject.Name,
            })
            .OrderBy(topic => topic.SubjectPosition)
            .ThenBy(topic => topic.ItemPosition)
            .ThenBy(topic => topic.Name)
            .ToListAsync(cancellationToken);

        List<SubjectProgressResponse> subjects =
        [
            .. topics
                .DistinctBy(topic => topic.Id)
                .GroupBy(topic => new { topic.SubjectSlug, topic.SubjectName })
                .Select(group =>
                {
                    List<TopicProgressResponse> progress =
                    [
                        .. group.Select(topic =>
                        {
                            var total = totals.GetValueOrDefault(topic.Id);
                            return new TopicProgressResponse(
                                topic.Slug,
                                topic.Name,
                                total?.Available ?? 0,
                                total?.Answered ?? 0,
                                total?.Correct ?? 0);
                        }),
                    ];
                    return new SubjectProgressResponse(
                        group.Key.SubjectSlug,
                        group.Key.SubjectName,
                        progress.Sum(topic => topic.Available),
                        progress.Sum(topic => topic.Answered),
                        progress.Sum(topic => topic.Correct),
                        progress);
                }),
        ];

        return TypedResults.Ok(new PracticeProgressResponse(
            examNotice.Name,
            subjects.Sum(subject => subject.Available),
            subjects.Sum(subject => subject.Answered),
            subjects.Sum(subject => subject.Correct),
            subjects));
    }

    private static Task<ChosenExamNotice?> GetChosenExamNoticeAsync(
        AppDbContext db,
        Guid userId,
        CancellationToken cancellationToken) =>
        db.StudyGoals
            .Where(goal => goal.UserId == userId)
            .Select(goal => new ChosenExamNotice(goal.ExamNoticeId, goal.ExamNotice.Name))
            .SingleOrDefaultAsync(cancellationToken);

    private static ProblemHttpResult ExamNoticeRequired() => TypedResults.Problem(
        "Escolha um edital antes de praticar.",
        statusCode: StatusCodes.Status409Conflict);

    private static IQueryable<Question> AvailableQuestions(AppDbContext db, Guid examNoticeId)
    {
        var topicIds = db.ExamNotices
            .Where(notice => notice.Id == examNoticeId)
            .SelectMany(notice => notice.Subjects)
            .SelectMany(subject => subject.Items)
            .SelectMany(item => item.Topics)
            .Select(topic => topic.Id);

        return db.Questions
            .AsNoTracking()
            .Where(question => !question.IsVoided
                && question.UnusableReason == null
                && topicIds.Contains(question.TopicId));
    }

    private static IQueryable<Attempt> WithLastChoice(IQueryable<Question> questions, Guid userId) =>
        questions.Select(question => new Attempt
        {
            Question = question,
            LastChoice = question.Answers
                .Where(answer => answer.UserId == userId)
                .OrderByDescending(answer => answer.AnsweredAt)
                .ThenByDescending(answer => answer.Id)
                .Select(answer => answer.Choice)
                .FirstOrDefault(),
        });

    private sealed record ChosenExamNotice(Guid Id, string Name);

    private sealed class Attempt
    {
        public required Question Question { get; init; }

        public string? LastChoice { get; init; }
    }
}

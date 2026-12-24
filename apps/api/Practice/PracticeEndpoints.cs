using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Passway.Api.Auth;
using Passway.Api.StudyGoals;
using Passway.Api.StudyPlans;
using Passway.Api.Validation;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.Exams;

namespace Passway.Api.Practice;

internal static class PracticeEndpoints
{
    public static void MapPractice(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/practice")
            .WithTags("Practice")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/questions/next", GetNextAsync)
            .WithName("GetNextQuestion")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/answers", AnswerAsync)
            .WithName("SubmitAnswer")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        group.MapGet("/progress", GetProgressAsync)
            .WithName("GetPracticeProgress")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PracticeQuestionResponse>, NoContent, NotFound, ProblemHttpResult>> GetNextAsync(
        [NoControlCharacters] string? subject,
        [NoControlCharacters] string? topic,
        [EnumDataType(typeof(PracticeMode))] PracticeMode? mode,
        Guid? after,
        string? examNotice,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        var studied = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        if (studied.Count == 0)
        {
            return ExamNoticeRequired();
        }

        var notices = studied.WithSlug(examNotice);
        if (notices.Count == 0)
        {
            return TypedResults.NotFound();
        }

        var questions = PracticeQueries.AvailableQuestions(db, notices.GetIds());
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
                .Select(question => new PracticeQueries.QuestionCursor(
                    question.Exam.Year,
                    question.Exam.Slug,
                    question.Number))
                .SingleOrDefaultAsync(cancellationToken);
            if (cursor is null)
            {
                return TypedResults.NotFound();
            }

            questions = questions.After(cursor);
        }

        var attempts = questions.WithLastChoice(userId);
        attempts = mode == PracticeMode.Wrong
            ? attempts.Where(attempt => attempt.LastChoice != null && attempt.LastChoice != attempt.Question.CorrectChoice)
            : attempts.Where(attempt => attempt.LastChoice == null);

        var nextQuestion = await attempts
            .Select(attempt => attempt.Question)
            .OrderByNewestExam()
            .Select(PracticeQueries.ToResponse)
            .FirstOrDefaultAsync(cancellationToken);

        return nextQuestion is null ? TypedResults.NoContent() : TypedResults.Ok(nextQuestion);
    }

    private static async Task<Results<Ok<AnswerResultResponse>, NotFound, ProblemHttpResult>> AnswerAsync(
        SubmitAnswerRequest request,
        [FromHeader(Name = IdempotencyKey.Header)] Guid idempotencyKey,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var stored = await db.Answers
            .Where(answer => answer.UserId == userId && answer.IdempotencyKey == idempotencyKey)
            .Join(
                db.Questions,
                answer => answer.QuestionId,
                question => question.Id,
                (answer, question) => new { answer.QuestionId, answer.Choice, question.CorrectChoice })
            .SingleOrDefaultAsync(cancellationToken);
        if (stored is not null)
        {
            return stored.QuestionId == request.QuestionId && stored.Choice == request.Choice
                ? TypedResults.Ok(CreateResult(stored.Choice, stored.CorrectChoice!))
                : IdempotencyKey.Reused();
        }

        var studied = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        var question = await PracticeQueries.AnswerableQuestions(db, studied.GetIds(), userId)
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
            return studied.Count == 0 ? ExamNoticeRequired() : TypedResults.NotFound();
        }

        if (!QuestionChoices.For(question.Type, question.Letters).Contains(request.Choice))
        {
            return TypedResults.Problem(
                "Escolha uma das opções da questão.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var now = clock.GetUtcNow();
        db.Answers.Add(new Answer
        {
            UserId = userId,
            QuestionId = request.QuestionId,
            Choice = request.Choice,
            AnsweredAt = now,
            IdempotencyKey = idempotencyKey,
        });
        await db.SaveChangesAsync(cancellationToken);
        await db.CompleteAnsweredSessionsAsync(userId, [request.QuestionId], now, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return TypedResults.Ok(CreateResult(request.Choice, question.CorrectChoice));
    }

    private static AnswerResultResponse CreateResult(string choice, string correctChoice) =>
        new(choice == correctChoice, correctChoice);

    private static async Task<Results<Ok<PracticeProgressResponse>, NotFound, ProblemHttpResult>> GetProgressAsync(
        string? examNotice,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        var studied = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);
        if (studied.Count == 0)
        {
            return ExamNoticeRequired();
        }

        var notices = studied.WithSlug(examNotice);
        if (notices.Count == 0)
        {
            return TypedResults.NotFound();
        }

        var subjects = await PracticeQueries.GetProgressAsync(db, notices.GetIds(), userId, cancellationToken);

        return TypedResults.Ok(new PracticeProgressResponse(
            notices[0].Name,
            subjects.Sum(subject => subject.Available),
            subjects.Sum(subject => subject.Answered),
            subjects.Sum(subject => subject.Correct),
            subjects,
            await GetProgressByNoticeAsync(db, notices, userId, cancellationToken)));
    }

    private static async Task<List<ExamNoticeProgressResponse>> GetProgressByNoticeAsync(
        AppDbContext db,
        IReadOnlyList<StudiedNotice> notices,
        Guid userId,
        CancellationToken cancellationToken)
    {
        List<ExamNoticeProgressResponse> progress = [];
        foreach (var notice in notices)
        {
            var totals = await PracticeQueries.GetTopicTotalsAsync(db, [notice.Id], userId, cancellationToken);
            progress.Add(new ExamNoticeProgressResponse(
                notice.Slug,
                notice.Name,
                totals.Values.Sum(total => total.Available),
                totals.Values.Sum(total => total.Answered),
                totals.Values.Sum(total => total.Correct)));
        }

        return progress;
    }

    private static ProblemHttpResult ExamNoticeRequired() => TypedResults.Problem(
        "Escolha um edital antes de praticar.",
        statusCode: StatusCodes.Status409Conflict);
}

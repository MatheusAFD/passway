using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Passway.Api.Auth;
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
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapGet("/progress", GetProgressAsync)
            .WithName("GetPracticeProgress")
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<PracticeQuestionResponse>, NoContent, NotFound, ProblemHttpResult>> GetNextAsync(
        [NoControlCharacters] string? subject,
        [NoControlCharacters] string? topic,
        [EnumDataType(typeof(PracticeMode))] PracticeMode? mode,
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

        var questions = PracticeQueries.AvailableQuestions(db, examNotice.Id);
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

        return nextQuestion is null ? TypedResults.NoContent() : TypedResults.Ok(nextQuestion);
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

        var question = await PracticeQueries.AvailableQuestions(db, examNotice.Id)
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

        var subjects = await PracticeQueries.GetProgressAsync(db, examNotice.Id, userId, cancellationToken);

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

    private sealed record ChosenExamNotice(Guid Id, string Name);
}

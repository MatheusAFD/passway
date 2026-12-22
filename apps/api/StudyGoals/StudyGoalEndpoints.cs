using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Passway.Api.Auth;
using Passway.Data;

namespace Passway.Api.StudyGoals;

internal static class StudyGoalEndpoints
{
    private const int MaxYearsUntilExam = 5;

    public static void MapStudyGoal(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/study-goal")
            .WithTags("StudyGoal")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", GetAsync).WithName("GetStudyGoal");
        group.MapPut("/", SetAsync)
            .WithName("SetStudyGoal")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Results<Ok<StudyGoalResponse>, NoContent>> GetAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        var goal = await db.StudyGoals
            .AsNoTracking()
            .Where(goal => goal.UserId == userId)
            .Select(goal => new StudyGoalResponse(
                goal.ExamNotice.Slug,
                goal.ExamNotice.Name,
                goal.ExamDate ?? goal.ExamNotice.ExamDate))
            .SingleOrDefaultAsync(cancellationToken);

        return goal is null ? TypedResults.NoContent() : TypedResults.Ok(goal);
    }

    private static async Task<Results<Ok<StudyGoalResponse>, NotFound, ProblemHttpResult>> SetAsync(
        SetStudyGoalRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(now.ToSaoPaulo());
        if (request.ExamDate < today)
        {
            return TypedResults.Problem(
                "A data da prova já passou.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        if (request.ExamDate > today.AddYears(MaxYearsUntilExam))
        {
            return TypedResults.Problem(
                $"Escolha uma data nos próximos {MaxYearsUntilExam} anos.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var notice = await db.ExamNotices
            .AsNoTracking()
            .SingleOrDefaultAsync(notice => notice.Slug == request.ExamNoticeSlug, cancellationToken);
        if (notice is null)
        {
            return TypedResults.NotFound();
        }

        // Upsert in one statement so a double click cannot violate the one-goal-per-user key.
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "StudyGoals" ("UserId", "ExamNoticeId", "ExamDate", "UpdatedAt")
            VALUES ({user.GetUserId()}, {notice.Id}, {request.ExamDate}, {now})
            ON CONFLICT ("UserId") DO UPDATE SET
                "ExamNoticeId" = EXCLUDED."ExamNoticeId",
                "ExamDate" = EXCLUDED."ExamDate",
                "UpdatedAt" = EXCLUDED."UpdatedAt"
            """,
            cancellationToken);

        return TypedResults.Ok(new StudyGoalResponse(
            notice.Slug,
            notice.Name,
            request.ExamDate ?? notice.ExamDate));
    }
}

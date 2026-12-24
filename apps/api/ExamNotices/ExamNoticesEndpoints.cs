using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Passway.Api.Auth;
using Passway.Data;
using Passway.Domain;

namespace Passway.Api.ExamNotices;

internal static class ExamNoticesEndpoints
{
    public static void MapExamNotices(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/exam-notices")
            .WithTags("ExamNotices")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", ListAsync).WithName("ListExamNotices");
        group.MapGet("/{slug}", GetAsync)
            .WithName("GetExamNotice")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{slug}", RemoveAsync)
            .WithName("RemoveExamNotice")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<List<ExamNoticeSummaryResponse>>> ListAsync(
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var notices = await db.ExamNotices
            .AsNoTracking()
            .VisibleTo(user.GetUserId())
            .OrderBy(notice => notice.Name)
            .Select(notice => new ExamNoticeSummaryResponse(
                notice.Slug,
                notice.Name,
                notice.Organization,
                notice.Board,
                notice.Year,
                notice.ExamDate,
                notice.Subjects.Count,
                notice.OwnerId != null))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(notices);
    }

    private static async Task<Results<Ok<ExamNoticeDetailResponse>, NotFound>> GetAsync(
        string slug,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var notice = await db.ExamNotices
            .AsNoTracking()
            .VisibleTo(user.GetUserId())
            .AsSplitQuery()
            .Include(notice => notice.Subjects.OrderBy(subject => subject.Position))
            .ThenInclude(subject => subject.Items.OrderBy(item => item.Position))
            .ThenInclude(item => item.Topics.OrderBy(topic => topic.Name))
            .SingleOrDefaultAsync(notice => notice.Slug == slug, cancellationToken);
        if (notice is null)
        {
            return TypedResults.NotFound();
        }

        var shares = ExamShare.Calculate(
            [.. notice.Subjects.Select(subject => new SubjectWeight(subject.Weight, subject.QuestionCount))]);

        return TypedResults.Ok(new ExamNoticeDetailResponse(
            notice.Slug,
            notice.Name,
            notice.Organization,
            notice.Board,
            notice.Year,
            notice.ExamDate,
            notice.OwnerId is not null,
            [.. notice.Subjects.Zip(shares, (subject, share) => new ExamNoticeSubjectResponse(
                subject.Name,
                subject.Weight,
                subject.QuestionCount,
                subject.IsQuestionCountEstimated,
                share,
                [.. subject.Items.Select(item => new ExamNoticeItemResponse(
                    item.Text,
                    [.. item.Topics.Select(topic => new TopicResponse(topic.Slug, topic.Name))]))]))]));
    }

    private static async Task<Results<NoContent, NotFound>> RemoveAsync(
        string slug,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);
        var notice = await db.ExamNotices
            .VisibleTo(userId)
            .SingleOrDefaultAsync(notice => notice.Slug == slug && notice.OwnerId == userId, cancellationToken);
        if (notice is null)
        {
            return TypedResults.NotFound();
        }

        notice.RemovedAt = clock.GetUtcNow();
        await db.StudyGoals.Where(goal => goal.ExamNoticeId == notice.Id).ExecuteDeleteAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return TypedResults.NoContent();
    }
}

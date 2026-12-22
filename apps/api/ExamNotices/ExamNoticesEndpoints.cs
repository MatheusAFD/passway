using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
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
    }

    private static async Task<Ok<List<ExamNoticeSummaryResponse>>> ListAsync(
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var notices = await db.ExamNotices
            .AsNoTracking()
            .OrderBy(notice => notice.Name)
            .Select(notice => new ExamNoticeSummaryResponse(
                notice.Slug,
                notice.Name,
                notice.Organization,
                notice.Board,
                notice.Year,
                notice.ExamDate,
                notice.Subjects.Count))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(notices);
    }

    private static async Task<Results<Ok<ExamNoticeDetailResponse>, NotFound>> GetAsync(
        string slug,
        AppDbContext db,
        CancellationToken cancellationToken)
    {
        var notice = await db.ExamNotices
            .AsNoTracking()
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
            [.. notice.Subjects.Zip(shares, (subject, share) => new ExamNoticeSubjectResponse(
                subject.Name,
                subject.Weight,
                subject.QuestionCount,
                share,
                [.. subject.Items.Select(item => new ExamNoticeItemResponse(
                    item.Text,
                    [.. item.Topics.Select(topic => new TopicResponse(topic.Slug, topic.Name))]))]))]));
    }
}

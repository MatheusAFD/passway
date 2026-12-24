using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal sealed class NoticeAnalysisService(
    AppDbContext db,
    NoticeDraftService drafts,
    NoticeComparer comparer,
    IOptions<ExamNoticeUploadOptions> options,
    TimeProvider clock)
{
    private const int MaxContentLength = 150_000;

    private const int MaxItems = 250;

    public async Task<(ExamNoticeDraftResponse? Draft, NoticeUploadError? Error)> AnalyzeAsync(
        Guid userId,
        AnalyzeExamNoticeRequest request,
        CancellationToken cancellationToken)
    {
        var draft = await db.OpenDrafts(userId, clock.GetUtcNow())
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        if (draft is null)
        {
            return (null, NoticeUploadError.NoDraft);
        }

        var (cut, cutError) = Cut(draft.Pages, request);
        if (cut is null)
        {
            return (null, cutError);
        }

        if (!await StartAsync(userId, cancellationToken))
        {
            return (null, NoticeUploadError.DayLimit);
        }

        var topics = await db.GetKnownTopicsAsync(userId, cancellationToken);
        var (comparison, error) = await comparer.CompareAsync(
            userId, cut, topics, NoticeRuleText.Find(draft.Pages), cancellationToken);
        if (comparison is null)
        {
            return (null, error);
        }

        var review = NoticeReviewBuilder.Build(draft.Pages, cut, comparison, topics).Write();
        var savedDrafts = await db.ExamNoticeDrafts
            .Where(saved => saved.Id == draft.Id)
            .ExecuteUpdateAsync(saved => saved.SetProperty(row => row.Review, review), cancellationToken);
        return savedDrafts == 0
            ? (null, NoticeUploadError.DraftReplaced)
            : (await drafts.GetAsync(userId, cancellationToken), null);
    }

    private static (NoticeCut? Cut, NoticeUploadError? Error) Cut(
        IReadOnlyList<string> pages,
        AnalyzeExamNoticeRequest request)
    {
        NoticeCut? cut;
        if (request.PositionNumber is { } number)
        {
            cut = NoticeCutter.CutPosition(pages, number);
            if (cut is null)
            {
                return (null, NoticeUploadError.PositionNotFound);
            }
        }
        else if (request is { PositionName: { } name, FirstPage: { } first, LastPage: { } last })
        {
            cut = NoticeCutter.CutPages(pages, name, first, last);
        }
        else
        {
            return (null, NoticeUploadError.PositionNotChosen);
        }

        if (cut is null)
        {
            return (null, NoticeUploadError.WithoutContent);
        }

        var items = cut.Subjects.SelectMany(subject => subject.Items).ToList();
        return items.Count > MaxItems || items.Sum(item => item.Text.Length) > MaxContentLength
            ? (null, NoticeUploadError.TooMuchContent)
            : (cut, null);
    }

    private async Task<bool> StartAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);
        var now = clock.GetUtcNow();
        var dayAgo = now.AddDays(-1);
        var count = await db.ExamNoticeAnalyses.CountAsync(
            analysis => analysis.UserId == userId && analysis.StartedAt > dayAgo,
            cancellationToken);
        if (count >= options.Value.AnalysesPerDay)
        {
            return false;
        }

        db.ExamNoticeAnalyses.Add(new ExamNoticeAnalysis { UserId = userId, StartedAt = now });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}

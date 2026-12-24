using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal sealed class NoticeDraftService(AppDbContext db, NoticePdfReader reader, TimeProvider clock)
{
    public async Task<(ExamNoticeDraftResponse? Draft, NoticeUploadError? Error)> UploadAsync(
        Guid userId,
        Stream pdf,
        long? length,
        CancellationToken cancellationToken)
    {
        var (pages, error) = await reader.ReadAsync(pdf, length, cancellationToken);
        if (pages is null)
        {
            return (null, error);
        }

        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);
        var now = clock.GetUtcNow();
        await db.ReplacedDrafts(userId, now).ExecuteDeleteAsync(cancellationToken);
        db.ExamNoticeDrafts.Add(new ExamNoticeDraft { UserId = userId, Pages = pages, CreatedAt = now });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await GetAsync(userId, cancellationToken), null);
    }

    public async Task<ExamNoticeDraftResponse?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var draft = await db.OpenDrafts(userId, clock.GetUtcNow())
            .AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken);
        if (draft is null)
        {
            return null;
        }

        var positions = NoticeCutter.FindPositions(draft.Pages)
            .Select(position => new NoticePositionResponse(position.Number, position.Name));
        return new ExamNoticeDraftResponse(
            draft.Pages.Count,
            [.. positions],
            await DescribeReviewAsync(userId, draft, cancellationToken));
    }

    public async Task DiscardAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);
        await db.ExamNoticeDrafts.Where(draft => draft.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<NoticeReviewResponse?> DescribeReviewAsync(
        Guid userId,
        ExamNoticeDraft draft,
        CancellationToken cancellationToken)
    {
        if (draft.ReadReview() is not { } review)
        {
            return null;
        }

        var topics = await db.GetKnownTopicsAsync(userId, cancellationToken);
        return new NoticeReviewResponse(
            review.Id,
            review.PositionName,
            review.Rules,
            review.Subjects,
            review.SkippedSubjects,
            [
                .. topics.Select(topic => new KnownTopicResponse(
                    topic.Slug,
                    topic.Name,
                    topic.SubjectName,
                    topic.ExamNoticeName,
                    topic.Text)),
            ]);
    }
}

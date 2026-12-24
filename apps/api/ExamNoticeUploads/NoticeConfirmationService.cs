using Microsoft.EntityFrameworkCore;
using Passway.Api.StudyGoals;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;

namespace Passway.Api.ExamNoticeUploads;

internal sealed class NoticeConfirmationService(AppDbContext db, StudyGoalService goals, TimeProvider clock)
{
    public async Task<(AddedExamNoticeResponse? Added, NoticeUploadError? Error)> ConfirmAsync(
        Guid userId,
        ConfirmExamNoticeRequest request,
        CancellationToken cancellationToken)
    {
        var (slug, error) = await SaveAsync(userId, request, cancellationToken);
        if (slug is null)
        {
            return (null, error);
        }

        var (goal, _) = await goals.SaveAsync(
            userId, slug, examDate: null, StudyPriority.Normal, CancellationToken.None);
        return (new AddedExamNoticeResponse(slug, IsStudying: goal is not null), null);
    }

    private async Task<(string? Slug, NoticeUploadError? Error)> SaveAsync(
        Guid userId,
        ConfirmExamNoticeRequest request,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);
        var draft = await db.OpenDrafts(userId, clock.GetUtcNow()).SingleOrDefaultAsync(cancellationToken);
        if (draft is null)
        {
            return (null, NoticeUploadError.NoDraft);
        }

        if (draft.ReadReview() is not { } review || review.Id != request.ReviewId)
        {
            return (null, NoticeUploadError.DraftReplaced);
        }

        var topics = await db.Topics
            .VisibleTo(userId)
            .Include(topic => topic.Subject)
            .ToDictionaryAsync(topic => topic.Slug, cancellationToken);
        if (!ConfirmedReview.IsComplete(review, request.Subjects, topics.Keys))
        {
            return (null, NoticeUploadError.IncompleteReview);
        }

        var subjects = await db.Subjects.VisibleTo(userId).ToListAsync(cancellationToken);
        var boards = await db.Exams.Select(exam => exam.Board).Distinct().ToListAsync(cancellationToken);
        var builder = new ExamNoticeBuilder(userId, review, topics, subjects, boards);
        var notice = builder.Build(request);
        if (notice.Subjects.Sum(subject => subject.QuestionCount) == 0)
        {
            return (null, NoticeUploadError.WithoutQuestions);
        }

        db.ExamNotices.Add(notice);
        db.TopicSimilarities.AddRange(builder.Similarities);
        db.ExamNoticeDrafts.Remove(draft);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(CancellationToken.None);
        return (notice.Slug, null);
    }
}

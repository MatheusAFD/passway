using System.Text.Json;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.ExamNoticeUploads;

internal static class NoticeDraftQueries
{
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(7);

    public static IQueryable<ExamNoticeDraft> OpenDrafts(this AppDbContext db, Guid userId, DateTimeOffset now)
    {
        var oldest = now - MaxAge;
        return db.ExamNoticeDrafts.Where(draft => draft.UserId == userId && draft.CreatedAt > oldest);
    }

    public static IQueryable<ExamNoticeDraft> ReplacedDrafts(this AppDbContext db, Guid userId, DateTimeOffset now)
    {
        var oldest = now - MaxAge;
        return db.ExamNoticeDrafts.Where(draft => draft.UserId == userId || draft.CreatedAt <= oldest);
    }

    public static NoticeReview? ReadReview(this ExamNoticeDraft draft) =>
        draft.Review is null
            ? null
            : JsonSerializer.Deserialize<NoticeReview>(draft.Review, JsonSerializerOptions.Web);

    public static string Write(this NoticeReview review) =>
        JsonSerializer.Serialize(review, JsonSerializerOptions.Web);
}

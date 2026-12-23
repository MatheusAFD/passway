using System.Text.Json.Serialization;
using Passway.Api.Practice;

namespace Passway.Api.Assistant;

internal sealed record NoticeProgress(string ExamNotice, IReadOnlyList<SubjectProgressResponse> Subjects);

internal sealed record TopicProgress(
    [property: JsonIgnore] string Slug,
    IReadOnlyList<string> ExamNotices,
    string SubjectName,
    string Name,
    int Available,
    int Answered,
    int Correct)
{
    public decimal? AccuracyPercent => Percent.Of(Correct, Answered);

    public static List<TopicProgress> Merge(IReadOnlyList<NoticeProgress> notices)
    {
        var topics =
            from notice in notices
            from subject in notice.Subjects
            from topic in subject.Topics
            select new { notice.ExamNotice, SubjectName = subject.Name, Topic = topic };

        return
        [
            .. topics.GroupBy(item => item.Topic.Slug).Select(sameTopic =>
            {
                var (subjectName, topic) = (sameTopic.First().SubjectName, sameTopic.First().Topic);
                return new TopicProgress(
                    topic.Slug,
                    [.. sameTopic.Select(item => item.ExamNotice)],
                    subjectName,
                    topic.Name,
                    topic.Available,
                    topic.Answered,
                    topic.Correct);
            }),
        ];
    }
}

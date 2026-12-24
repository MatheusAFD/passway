using System.Globalization;
using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal static class NoticeReviewBuilder
{
    private const decimal DefaultWeight = 1;

    public static NoticeReview Build(
        IReadOnlyList<string> pages,
        NoticeCut cut,
        NoticeComparison comparison,
        IReadOnlyList<KnownTopic> topics)
    {
        var matches = NoticeAnswerChecker.Check(
            cut, comparison.Answers, topics.Select(topic => topic.Slug).ToHashSet());
        var rules = NoticeRuleChecker.Check(pages, comparison.Facts);
        var subjectRules = NoticeRuleChecker.CheckSubjects(pages, comparison.Facts);
        var counts = NoticeQuestionSplit.Split(cut.Subjects, rules, subjectRules);
        var subjectIds = cut.Subjects.Select(subject => subject.Id).ToHashSet();
        var subjectSlugs = topics.Select(topic => topic.SubjectSlug).ToHashSet();

        return new NoticeReview(
            Guid.CreateVersion7(),
            cut.PositionName,
            new NoticeReviewRulesResponse(
                CreateName(rules, cut.PositionName),
                rules.Organization,
                rules.Board,
                rules.Year,
                rules.ExamDate,
                rules.DurationMinutes,
                rules.WrongAnswerPenalty,
                rules.MinimumScore),
            [
                .. cut.Subjects.Zip(counts, (subject, count) => new NoticeReviewSubjectResponse(
                    subject.Id,
                    subject.Name,
                    subject.IsConditionUnclear,
                    count.Count,
                    count.IsEstimated,
                    subjectRules.GetValueOrDefault(subject.Id)?.Weight ?? DefaultWeight,
                    [
                        .. subject.Items.Select(item => new NoticeReviewItemResponse(
                            item.Id,
                            item.Text,
                            [.. (matches.GetValueOrDefault(item.Id) ?? []).Select(Describe)])),
                    ])),
            ],
            [.. cut.SkippedSubjects.Select(subject => new SkippedSubjectResponse(subject.Name, subject.Text))],
            comparison.SubjectSlugs
                .Where(subject => subjectIds.Contains(subject.Key) && subjectSlugs.Contains(subject.Value))
                .ToDictionary());
    }

    private static NoticeReviewTopicResponse Describe(TopicMatch match) =>
        new(match.Kind, match.Slug, match.Name, match.Difference);

    private static string CreateName(NoticeRules rules, string positionName)
    {
        string?[] origin = [rules.Acronym ?? rules.Organization, rules.Year?.ToString(CultureInfo.InvariantCulture)];
        var prefix = string.Join(' ', origin.OfType<string>());
        var name = prefix.Length == 0 ? positionName : $"{prefix}: {positionName}";
        return name.Length > ConfirmedRulesRequest.MaxNameLength
            ? $"{name[..(ConfirmedRulesRequest.MaxNameLength - 1)]}…"
            : name;
    }
}

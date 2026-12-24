namespace Passway.Domain.ExamNotices;

public sealed record SubjectQuestionCount(int? Count, bool IsEstimated);

public static class NoticeQuestionSplit
{
    public static IReadOnlyList<SubjectQuestionCount> Split(
        IReadOnlyList<NoticeSubject> subjects,
        NoticeRules rules,
        IReadOnlyDictionary<string, NoticeSubjectRules> subjectRules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        var hasCommonPart = subjects.Any(subject => subject.Part == NoticePart.Common);
        var specificTotal = hasCommonPart
            ? rules.SpecificQuestionCount
            : AddKnown(rules.CommonQuestionCount, rules.SpecificQuestionCount);
        var estimates = new Dictionary<string, int>();
        Estimate(NoticePart.Common, rules.CommonQuestionCount);
        Estimate(NoticePart.Specific, specificTotal);

        return
        [
            .. subjects.Select(subject => FindKnown(subject) is { } known
                ? new SubjectQuestionCount(known, IsEstimated: false)
                : estimates.TryGetValue(subject.Id, out var estimate)
                    ? new SubjectQuestionCount(estimate, IsEstimated: true)
                    : new SubjectQuestionCount(null, IsEstimated: false)),
        ];

        int? FindKnown(NoticeSubject subject) => subjectRules.GetValueOrDefault(subject.Id)?.QuestionCount;

        void Estimate(NoticePart part, int? total)
        {
            var ofPart = subjects.Where(subject => subject.Part == part).ToList();
            var unknown = ofPart.Where(subject => FindKnown(subject) is null).ToList();
            var left = total - ofPart.Sum(subject => FindKnown(subject) ?? 0);
            if (left is not > 0)
            {
                return;
            }

            foreach (var (subject, count) in unknown.Zip(EvenSplit.Of(left.Value, unknown.Count)))
            {
                estimates.Add(subject.Id, count);
            }
        }
    }

    private static int? AddKnown(int? first, int? second) =>
        first is null && second is null ? null : (first ?? 0) + (second ?? 0);
}

namespace Passway.Domain.ExamNotices;

public static class EvenSplit
{
    public static IReadOnlyList<int> Of(int total, int count) =>
        [.. Enumerable.Range(0, count).Select(index => (total / count) + (index < total % count ? 1 : 0))];
}

using System.Globalization;

namespace Passway.Domain.ExamNotices;

public static class NoticeCutter
{
    public static IReadOnlyList<NoticePosition> FindPositions(IReadOnlyList<string> pages) =>
        NoticeSection.Find(pages) is { } section ? [.. section.Positions.Select(found => found.Position)] : [];

    public static NoticeCut? CutPosition(IReadOnlyList<string> pages, int number)
    {
        if (NoticeSection.Find(pages) is not { } section
            || section.Positions.FirstOrDefault(found => found.Position.Number == number) is not { } chosen)
        {
            return null;
        }

        var blocks = section.SharedBlocks.Append(new NoticeBlock(string.Empty, chosen.Text, NoticePart.Specific));
        return Cut(blocks, chosen.Position.Name, number);
    }

    public static NoticeCut? CutPages(IReadOnlyList<string> pages, string positionName, int firstPage, int lastPage)
    {
        ArgumentNullException.ThrowIfNull(pages);
        if (firstPage < 1 || lastPage < firstPage || lastPage > pages.Count)
        {
            return null;
        }

        var text = NoticeText.Join(pages.Skip(firstPage - 1).Take(lastPage - firstPage + 1));
        return Cut([new NoticeBlock(string.Empty, text, NoticePart.Specific)], positionName, number: null);
    }

    private static NoticeCut? Cut(IEnumerable<NoticeBlock> blocks, string positionName, int? number)
    {
        var subjects = new List<NoticeSubject>();
        var skipped = new List<SkippedSubject>();
        foreach (var block in blocks)
        {
            AddSubjects(block, NoticeCondition.Read(block.Heading, number), block.Text);
        }

        return subjects.Count == 0 ? null : new NoticeCut(positionName, subjects, skipped);

        void AddSubjects(NoticeBlock block, ConditionResult blockCondition, string text)
        {
            foreach (var subject in NoticeSplitter.SplitSubjects(text, positionName))
            {
                var condition = NoticeCondition.Read(subject.Condition, number);
                if (blockCondition == ConditionResult.DoesNotApply)
                {
                    skipped.Add(new SkippedSubject(
                        subject.Name, NoticeText.OnOneLine($"{subject.Before} {subject.Body}")));
                }
                else if (condition == ConditionResult.DoesNotApply)
                {
                    var (body, after) = NoticeSplitter.SplitAtNextSubject(subject.Body);
                    skipped.Add(new SkippedSubject(subject.Name, NoticeText.OnOneLine(body)));
                    AddSubject(NoticeSplitter.CreateUnnamed(subject.Before, positionName), block.Part, blockCondition);
                    AddSubjects(block, blockCondition, after);
                }
                else
                {
                    AddSubject(
                        subject,
                        block.Part,
                        condition == ConditionResult.Unclear ? ConditionResult.Unclear : blockCondition);
                }
            }
        }

        void AddSubject(SubjectText subject, NoticePart part, ConditionResult condition)
        {
            var id = (subjects.Count + 1).ToString(CultureInfo.InvariantCulture);
            var items = NoticeSplitter.SplitItems(id, subject);
            if (items.Count > 0)
            {
                subjects.Add(new NoticeSubject(
                    id, subject.Name, part, condition == ConditionResult.Unclear, items));
            }
        }
    }
}

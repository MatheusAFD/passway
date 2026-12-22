using Passway.Domain.Exams;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.WordExtractor;

namespace Passway.Importer;

/// <summary>Reads two-column pages in reading order, keeping the lines that cross both columns whole.</summary>
internal static class PdfTextReader
{
    private const double BaselineTolerance = 3;
    private const double GutterWidth = 8;
    private const int LinesThatDefineMargin = 3;

    public static IReadOnlyList<TextLine> Read(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidDataException($"não achei o arquivo {path}");
        }

        using var document = PdfDocument.Open(path);
        return [.. document.GetPages().SelectMany(ReadPage)];
    }

    private static List<TextLine> ReadPage(Page page)
    {
        var middle = page.Width / 2;
        var fragments = GroupByBaseline(page).SelectMany(words => Split(words, middle)).ToList();
        var leftMargin = FindMargin(fragments.Where(fragment => fragment.Column != Column.Right));
        var rightMargin = FindMargin(fragments.Where(fragment => fragment.Column == Column.Right));

        var lines = new List<TextLine>();
        var left = new List<TextLine>();
        var right = new List<TextLine>();
        foreach (var fragment in fragments)
        {
            switch (fragment.Column)
            {
                case Column.Left:
                    left.Add(new TextLine(fragment.Start - leftMargin, fragment.Text));
                    break;
                case Column.Right:
                    right.Add(new TextLine(fragment.Start - rightMargin, fragment.Text));
                    break;
                default:
                    FlushColumns();
                    lines.Add(new TextLine(fragment.Start - leftMargin, fragment.Text));
                    break;
            }
        }

        FlushColumns();
        return lines;

        void FlushColumns()
        {
            lines.AddRange(left);
            lines.AddRange(right);
            left.Clear();
            right.Clear();
        }
    }

    private static List<List<Word>> GroupByBaseline(Page page)
    {
        var lines = new List<List<Word>>();
        var words = page.GetWords(NearestNeighbourWordExtractor.Instance)
            .Where(word => !string.IsNullOrWhiteSpace(word.Text))
            .OrderByDescending(Baseline);
        foreach (var word in words)
        {
            if (lines.Count == 0 || Baseline(lines[^1][0]) - Baseline(word) > BaselineTolerance)
            {
                lines.Add([]);
            }

            lines[^1].Add(word);
        }

        return lines;
    }

    private static IEnumerable<Fragment> Split(List<Word> words, double middle)
    {
        var left = words.Where(word => word.BoundingBox.Left < middle).OrderBy(word => word.BoundingBox.Left).ToList();
        var right = words.Where(word => word.BoundingBox.Left >= middle).OrderBy(word => word.BoundingBox.Left).ToList();
        var leftEnd = left.Count > 0 ? left[^1].BoundingBox.Right : 0;
        var rightStart = right.Count > 0 ? right[0].BoundingBox.Left : middle + GutterWidth;
        if (left.Count > 0 && rightStart - leftEnd < GutterWidth)
        {
            yield return ToFragment(Column.Both, [.. left, .. right]);
            yield break;
        }

        if (left.Count > 0)
        {
            yield return ToFragment(Column.Left, left);
        }

        if (right.Count > 0)
        {
            yield return ToFragment(Column.Right, right);
        }
    }

    private static Fragment ToFragment(Column column, List<Word> words) =>
        new(column, words[0].BoundingBox.Left, string.Join(' ', words.Select(word => word.Text)));

    private static double FindMargin(IEnumerable<Fragment> fragments)
    {
        var starts = fragments.Select(fragment => Math.Round(fragment.Start)).ToList();
        return starts
            .GroupBy(start => start)
            .Where(group => group.Count() >= LinesThatDefineMargin)
            .Select(group => group.Key)
            .DefaultIfEmpty(starts.DefaultIfEmpty(0).Min())
            .Min();
    }

    private static double Baseline(Word word) => word.Letters[0].StartBaseLine.Y;

    private enum Column
    {
        Left,
        Right,
        Both,
    }

    private sealed record Fragment(Column Column, double Start, string Text);
}

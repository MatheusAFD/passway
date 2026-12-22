using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Passway.Domain.Exams;

public sealed record ParsedExam(IReadOnlyList<PassageFile> Passages, IReadOnlyList<QuestionFile> Questions);

/// <summary>
/// Reads the layout Cebraspe uses: question numbers and commands sit on the margin, the rest of a question is
/// indented by 18pt and the first line of each paragraph of a passage by 29pt.
/// </summary>
public static partial class CebraspeExamParser
{
    private const double MarginLimit = 6;
    private const double ParagraphStart = 24;
    private const double SourceStart = 40;

    public static ParsedExam Parse(IReadOnlyList<TextLine> lines, IReadOnlyDictionary<int, string> answers)
    {
        var passages = new List<PassageFile>();
        var questions = new List<QuestionFile>();
        var preamble = new List<TextLine>();
        string? command = null;
        string? passageKey = null;
        StringBuilder? statement = null;
        var expectedNumber = answers.Keys.Min();

        foreach (var line in lines.Where(line => !IsPageDecoration(line.Text)))
        {
            if (line.Indent < MarginLimit
                && answers.ContainsKey(expectedNumber)
                && StartsQuestion(line.Text, expectedNumber))
            {
                FinishQuestion();
                ReadPreamble();
                statement = new StringBuilder(line.Text[(NumberOf(expectedNumber).Length + 1)..]);
                expectedNumber++;
            }
            else if (statement is not null && line.Indent is >= MarginLimit and < ParagraphStart)
            {
                Append(statement, line.Text);
            }
            else
            {
                FinishQuestion();
                if (SectionMarker().IsMatch(line.Text))
                {
                    preamble.Clear();
                }
                else if (!IsHeading(line.Text))
                {
                    preamble.Add(line);
                }
            }
        }

        FinishQuestion();
        return questions.Count == answers.Count
            ? new ParsedExam(passages, questions)
            : throw new InvalidDataException($"não achei a questão {expectedNumber} na prova");

        void FinishQuestion()
        {
            if (statement is null)
            {
                return;
            }

            var number = expectedNumber - 1;
            var isVoided = answers[number] == CebraspeAnswerKeyParser.Voided;
            questions.Add(new QuestionFile(
                number,
                QuestionType.TrueFalse,
                command,
                statement.ToString(),
                Options: [],
                Answer: isVoided ? null : answers[number],
                isVoided,
                passageKey,
                Topic: string.Empty,
                UnusableReason: null));
            statement = null;
        }

        void ReadPreamble()
        {
            if (preamble.Count == 0)
            {
                return;
            }

            var commandStart = FindCommandStart(preamble);
            command = commandStart < preamble.Count ? JoinLines(preamble[commandStart..]) : command;
            if (commandStart > 0)
            {
                var added = new PassageFile(NumberOf(passages.Count + 1), JoinParagraphs(preamble[..commandStart]));
                passages.Add(added);
                passageKey = added.Key;
            }
            else
            {
                passageKey = FindMentionedPassage(command, passages)?.Key;
            }

            preamble.Clear();
        }
    }

    private static int FindCommandStart(List<TextLine> preamble)
    {
        for (var index = preamble.Count - 1; index >= 0; index--)
        {
            var startsSentence = index == 0
                || preamble[index - 1].Indent >= SourceStart
                || SentenceEnd().IsMatch(preamble[index - 1].Text)
                || PassageTitle().IsMatch(preamble[index - 1].Text);
            if (startsSentence && CommandVerb().IsMatch(JoinLines(preamble[index..])))
            {
                return index;
            }
        }

        return preamble.Count;
    }

    private static PassageFile? FindMentionedPassage(string? command, List<PassageFile> passages)
    {
        if (command is null || passages.Count == 0)
        {
            return null;
        }

        var titled = passages
            .Select(passage => (Passage: passage, Title: PassageTitle().Match(passage.Text.Split('\n')[0]).Groups["code"].Value))
            .Where(candidate => candidate.Title.Length > 0 && command.Contains(candidate.Title, StringComparison.Ordinal))
            .OrderByDescending(candidate => candidate.Title.Length)
            .Select(candidate => candidate.Passage)
            .FirstOrDefault();

        return titled ?? (PassageMention().IsMatch(command) ? passages[^1] : null);
    }

    private static string JoinLines(IEnumerable<TextLine> lines)
    {
        var text = new StringBuilder();
        foreach (var line in lines)
        {
            Append(text, line.Text);
        }

        return text.ToString();
    }

    private static string JoinParagraphs(IEnumerable<TextLine> lines)
    {
        var paragraphs = new List<StringBuilder>();
        var isSource = false;
        var isTitle = false;
        foreach (var line in lines)
        {
            var isIndented = line.Indent >= ParagraphStart;
            if (paragraphs.Count == 0 || isTitle || (isSource ? !isIndented : isIndented))
            {
                paragraphs.Add(new StringBuilder());
                isSource = line.Indent >= SourceStart;
                isTitle = PassageTitle().IsMatch(line.Text);
            }

            Append(paragraphs[^1], line.Text);
        }

        return string.Join("\n\n", paragraphs);
    }

    private static void Append(StringBuilder text, string line)
    {
        var isSplitCompound = text.Length > 1 && text[^1] == '-' && char.IsLetter(text[^2]);
        if (text.Length > 0 && !isSplitCompound)
        {
            text.Append(' ');
        }

        text.Append(line);
    }

    private static bool StartsQuestion(string text, int number) =>
        text.StartsWith($"{NumberOf(number)} ", StringComparison.Ordinal);

    private static string NumberOf(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static bool IsPageDecoration(string text) =>
        string.IsNullOrWhiteSpace(text)
        || text.StartsWith("CEBRASPE –", StringComparison.Ordinal)
        || text == "Espaço livre";

    private static bool IsHeading(string text) =>
        text.Any(char.IsLetter) && !text.Any(char.IsLower) && !text.EndsWith('.');

    [GeneratedRegex("^--|--$")]
    private static partial Regex SectionMarker();

    [GeneratedRegex(@"[.!?:][”"")]*$")]
    private static partial Regex SentenceEnd();

    [GeneratedRegex(@"\b(julg|judge)", RegexOptions.IgnoreCase)]
    private static partial Regex CommandVerb();

    [GeneratedRegex(@"^Texto? (?<code>\S+)$")]
    private static partial Regex PassageTitle();

    [GeneratedRegex(@"\btexto?\b(?! (da|constitucional|legal))|\btabela\b|\bprecedente\b", RegexOptions.IgnoreCase)]
    private static partial Regex PassageMention();
}

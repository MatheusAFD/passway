using System.Globalization;

namespace Passway.Domain.Exams;

public static class CebraspeAnswerKeyParser
{
    public const string Voided = "X";

    private const string Padding = "0";

    public static IReadOnlyDictionary<int, string> Parse(IReadOnlyList<TextLine> lines)
    {
        var answers = new Dictionary<int, string>();
        int[] numbers = [];
        foreach (var line in lines)
        {
            var tokens = line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .SkipWhile(token => token is "Item" or "Gabarito")
                .Where(token => token != Padding)
                .ToArray();
            if (tokens.Length == 0)
            {
                continue;
            }

            if (tokens.All(token => token.All(char.IsAsciiDigit)))
            {
                numbers = [.. tokens.Select(token => int.Parse(token, CultureInfo.InvariantCulture))];
                continue;
            }

            if (numbers.Length > 0 && tokens.All(token => token is QuestionChoices.True or QuestionChoices.False or Voided))
            {
                if (tokens.Length != numbers.Length)
                {
                    throw new InvalidDataException(
                        $"o gabarito tem {numbers.Length} questões e {tokens.Length} respostas na mesma linha");
                }

                foreach (var (number, answer) in numbers.Zip(tokens))
                {
                    if (!answers.TryAdd(number, answer))
                    {
                        throw new InvalidDataException($"o gabarito traz a questão {number} mais de uma vez");
                    }
                }
            }

            numbers = [];
        }

        return answers.Count > 0 ? answers : throw new InvalidDataException("não achei respostas no gabarito");
    }
}

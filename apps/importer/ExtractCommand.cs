using System.Text.Json;
using Passway.Domain.Exams;

namespace Passway.Importer;

internal static class ExtractCommand
{
    /// <summary>Writes a draft that still needs the exam details and the topic of each question.</summary>
    public static string Run(string examPdf, string answerKeyPdf, string outputDirectory)
    {
        var slug = Path.GetFileNameWithoutExtension(examPdf).ToLowerInvariant().Replace('_', '-');
        var output = Path.Combine(outputDirectory, $"{slug}.json");
        if (File.Exists(output))
        {
            throw new InvalidDataException($"{output} já existe; apague o arquivo para extrair de novo");
        }

        var lines = PdfTextReader.Read(examPdf);
        if (!lines.Any(line => line.Text.Contains("CEBRASPE", StringComparison.Ordinal)))
        {
            throw new InvalidDataException("ainda não sei ler provas desta banca");
        }

        var answers = CebraspeAnswerKeyParser.Parse(PdfTextReader.Read(answerKeyPdf));
        var (passages, questions) = CebraspeExamParser.Parse(lines, answers);
        var exam = new ExamFile(slug, "Cebraspe", string.Empty, string.Empty, 0, string.Empty, passages, questions);

        Directory.CreateDirectory(outputDirectory);
        File.WriteAllText(output, JsonSerializer.Serialize(exam, ImporterJson.Options));
        return output;
    }
}

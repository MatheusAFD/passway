using System.Text.Json;
using Passway.Domain.Exams;

namespace Passway.Importer;

internal static class ExtractCommand
{
    private const string Board = "Cebraspe";

    private const string BoardMarker = "CEBRASPE";

    /// <summary>Writes a draft that still needs the exam details and the topic of each question.</summary>
    public static string Run(string examPdf, string answerKeyPdf, string outputDirectory)
    {
        var slug = Path.GetFileNameWithoutExtension(examPdf).ToLowerInvariant().Replace('_', '-');
        var draftPath = Path.Combine(outputDirectory, $"{slug}.json");
        if (File.Exists(draftPath))
        {
            throw new InvalidDataException($"{draftPath} já existe; apague o arquivo para extrair de novo");
        }

        var lines = PdfTextReader.Read(examPdf);
        if (!lines.Any(line => line.Text.Contains(BoardMarker, StringComparison.Ordinal)))
        {
            throw new InvalidDataException("ainda não sei ler provas desta banca");
        }

        var answers = CebraspeAnswerKeyParser.Parse(PdfTextReader.Read(answerKeyPdf));
        var (passages, questions) = CebraspeExamParser.Parse(lines, answers);
        var exam = new ExamFile(
            slug,
            Board,
            Organization: string.Empty,
            Position: string.Empty,
            Year: 0,
            SourceUrl: string.Empty,
            passages,
            questions);

        Directory.CreateDirectory(outputDirectory);
        File.WriteAllText(draftPath, JsonSerializer.Serialize(exam, ImporterJson.Options));
        return draftPath;
    }
}

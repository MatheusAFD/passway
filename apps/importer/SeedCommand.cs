using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Import;
using Passway.Domain.Exams;
using Passway.Domain.Import;

namespace Passway.Importer;

internal static class SeedCommand
{
    public static async Task RunAsync(string directory, bool examplesOnly, CancellationToken cancellationToken)
    {
        var content = FindContent(directory, examplesOnly);
        var catalog = Read<List<CatalogSubject>>(Path.Combine(directory, "catalog.json"));
        var examNotices = ReadAll<ExamNoticeFile>(content, "exam-notices");
        var exams = ReadAll<ExamFile>(content, "exams");

        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(LocalDatabase.ConnectionString).Options);
        var summary = await new ContentImporter(db).ImportAsync(catalog, examNotices, exams, cancellationToken);

        Console.WriteLine(
            $"{summary.ExamNotices} editais, {summary.Topics} assuntos e {summary.Questions} questões carregados");
    }

    // Real content stays out of the repository. Once there is any, examples would only distort the student's progress.
    internal static string FindContent(string directory, bool examplesOnly)
    {
        var privateContent = Path.Combine(directory, "private");
        var hasPrivateContent = FindFiles(privateContent, "exam-notices")
            .Concat(FindFiles(privateContent, "exams"))
            .Any();

        return hasPrivateContent && !examplesOnly ? privateContent : directory;
    }

    private static List<T> ReadAll<T>(string content, string folder) =>
        [.. FindFiles(content, folder).Select(Read<T>)];

    private static IEnumerable<string> FindFiles(string content, string folder)
    {
        var path = Path.Combine(content, folder);
        return Directory.Exists(path)
            ? Directory.EnumerateFiles(path, "*.json").Order(StringComparer.Ordinal)
            : [];
    }

    private static T Read<T>(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), ImporterJson.Options)
                ?? throw new InvalidDataException($"{path}: arquivo vazio");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"{path}: {exception.Message}", exception);
        }
    }
}

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Import;
using Passway.Domain.Exams;
using Passway.Domain.Import;

namespace Passway.Importer;

internal static class SeedCommand
{
    public static async Task RunAsync(string directory, CancellationToken cancellationToken)
    {
        // Real exam notices and exams stay out of the repository, in the same layout as the public ones.
        string[] sources = [directory, Path.Combine(directory, "private")];
        var catalog = Read<List<CatalogSubject>>(Path.Combine(directory, "catalog.json"));
        var examNotices = ReadAll<ExamNoticeFile>(sources, "exam-notices");
        var exams = ReadAll<ExamFile>(sources, "exams");

        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(LocalDatabase.ConnectionString).Options);
        var summary = await new ContentImporter(db).ImportAsync(catalog, examNotices, exams, cancellationToken);

        Console.WriteLine(
            $"{summary.ExamNotices} editais, {summary.Topics} assuntos e {summary.Questions} questões carregados");
    }

    private static List<T> ReadAll<T>(IEnumerable<string> sources, string folder) =>
        [.. sources
            .Select(source => Path.Combine(source, folder))
            .Where(Directory.Exists)
            .SelectMany(path => Directory.EnumerateFiles(path, "*.json").Order(StringComparer.Ordinal))
            .Select(Read<T>)];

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

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Rumo.Data;
using Rumo.Data.Import;
using Rumo.Domain.Import;

var directory = args.FirstOrDefault() ?? "data";
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web)
{
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true,
};

try
{
    var catalog = Read<List<CatalogSubject>>(Path.Combine(directory, "catalog.json"));
    var editais = Directory.EnumerateFiles(Path.Combine(directory, "editais"), "*.json")
        .Order(StringComparer.Ordinal)
        .Select(Read<EditalFile>)
        .ToList();

    await using var db = new AppDbContext(
        new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(LocalDatabase.ConnectionString).Options);
    var summary = await new EditalImporter(db).ImportAsync(catalog, editais, CancellationToken.None);

    Console.WriteLine($"{summary.Editais} editais e {summary.Topics} assuntos carregados");
    return 0;
}
catch (ImportValidationException exception)
{
    foreach (var error in exception.Errors)
    {
        await Console.Error.WriteLineAsync(error);
    }

    return 1;
}
catch (InvalidDataException exception)
{
    await Console.Error.WriteLineAsync(exception.Message);
    return 1;
}

T Read<T>(string path)
{
    try
    {
        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), json)
            ?? throw new InvalidDataException($"{path}: arquivo vazio");
    }
    catch (JsonException exception)
    {
        throw new InvalidDataException($"{path}: {exception.Message}", exception);
    }
}

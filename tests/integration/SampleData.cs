using Passway.Data.Import;
using Passway.Domain.Exams;
using Passway.Domain.Import;

namespace Passway.Integration.Tests;

internal static class SampleData
{
    public static readonly ExamNoticeFile Court = new(
        "court",
        "Tribunal",
        "TJ",
        "FGV",
        2027,
        new DateOnly(2027, 6, 14),
        [
            new("portugues", "Português", 1m, 20, [new("Crase e sintaxe", ["crase", "sintaxe"]), new("Crase", ["crase"])]),
            new("direito", "Direito", 2m, 30, [new("Atos", ["atos"])]),
        ]);

    public static readonly ExamNoticeFile Agency = new(
        "agency",
        "Agência",
        "AG",
        "Cebraspe",
        2027,
        null,
        [new("portugues", "Português", 1m, 10, [new("Crase", ["crase"])])]);

    private static readonly IReadOnlyList<CatalogSubject> Catalog =
    [
        new("portugues", "Língua Portuguesa", [new("crase", "Crase"), new("sintaxe", "Sintaxe")]),
        new("direito", "Direito Administrativo", [new("atos", "Atos administrativos")]),
    ];

    public static async Task LoadAsync(ApiFactory api, CancellationToken cancellationToken, params ExamFile[] exams)
    {
        await using var db = api.CreateContext();
        await new ContentImporter(db).ImportAsync(Catalog, [Court, Agency], exams, cancellationToken);
    }
}

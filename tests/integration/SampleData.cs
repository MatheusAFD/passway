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
        new(100, null, 0m, null, []),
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
        new(20, null, 1m, null, []),
        [new("portugues", "Português", 1m, 10, [new("Crase", ["crase"])])]);

    private static readonly IReadOnlyList<CatalogSubject> Catalog =
    [
        new("portugues", "Língua Portuguesa", [new("crase", "Crase"), new("sintaxe", "Sintaxe")]),
        new("direito", "Direito Administrativo", [new("atos", "Atos administrativos")]),
    ];

    public static Task LoadAsync(ApiFactory api, CancellationToken cancellationToken, params ExamFile[] exams) =>
        LoadAsync(api, [Court, Agency], exams, cancellationToken);

    public static async Task LoadAsync(
        ApiFactory api,
        IReadOnlyList<ExamNoticeFile> examNotices,
        IReadOnlyList<ExamFile> exams,
        CancellationToken cancellationToken)
    {
        await using var db = api.CreateContext();
        await new ContentImporter(db).ImportAsync(Catalog, examNotices, exams, cancellationToken);
    }
}

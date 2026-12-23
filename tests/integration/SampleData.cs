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
        new(
            DurationMinutes: 100,
            OfficialDurationMinutes: null,
            WrongAnswerPenalty: 0m,
            MinimumScore: null,
            Parts: []),
        [
            new(
                "portugues",
                "Português",
                Weight: 1m,
                QuestionCount: 20,
                [new("Crase e sintaxe", ["crase", "sintaxe"]), new("Crase", ["crase"])]),
            new("direito", "Direito", Weight: 2m, QuestionCount: 30, [new("Atos", ["atos"])]),
        ]);

    public static readonly ExamNoticeFile Agency = new(
        "agency",
        "Agência",
        "AG",
        "Cebraspe",
        2027,
        ExamDate: null,
        new(
            DurationMinutes: 20,
            OfficialDurationMinutes: null,
            WrongAnswerPenalty: 1m,
            MinimumScore: null,
            Parts: []),
        [new("portugues", "Português", Weight: 1m, QuestionCount: 10, [new("Crase", ["crase"])])]);

    public static readonly ExamNoticeFile Council = new(
        "council",
        "Conselho",
        "CN",
        "FGV",
        2027,
        new DateOnly(2027, 9, 12),
        new(
            DurationMinutes: 60,
            OfficialDurationMinutes: null,
            WrongAnswerPenalty: 0m,
            MinimumScore: null,
            Parts: []),
        [
            new("direito", "Direito", Weight: 1m, QuestionCount: 10, [new("Atos", ["atos"])]),
            new("penal", "Penal", Weight: 1m, QuestionCount: 10, [new("Crimes", ["crimes"])]),
        ]);

    private static readonly IReadOnlyList<CatalogSubject> Catalog =
    [
        new("portugues", "Língua Portuguesa", [new("crase", "Crase"), new("sintaxe", "Sintaxe")]),
        new("direito", "Direito Administrativo", [new("atos", "Atos administrativos")]),
        new("penal", "Direito Penal", [new("crimes", "Crimes")]),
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

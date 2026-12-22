using Microsoft.EntityFrameworkCore;
using Rumo.Data;
using Rumo.Data.Entities;
using Rumo.Data.Import;
using Rumo.Domain.Import;

namespace Rumo.Integration.Tests;

[TestClass]
public sealed class EditalImporterTests(TestContext testContext)
{
    private static readonly IReadOnlyList<CatalogSubject> Catalog =
        [new("portugues", "Língua Portuguesa", [new("crase", "Crase"), new("sintaxe", "Sintaxe")])];

    private string _connectionString = string.Empty;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task CreateDatabaseAsync() =>
        _connectionString = await PostgresServer.CreateDatabaseAsync(Token);

    [TestMethod]
    public async Task ImportAsync_NewFiles_ReturnsSummaryAndStoresTree()
    {
        var summary = await ImportAsync(Edital("tj", "crase", "sintaxe"));

        await using var db = CreateContext();
        var edital = await db.Editais
            .Include(e => e.Subjects).ThenInclude(s => s.Items).ThenInclude(i => i.Topics)
            .SingleAsync(Token);
        var subject = Assert.ContainsSingle(edital.Subjects);
        Assert.AreEqual(new ImportSummary(1, 2), summary);
        CollectionAssert.AreEqual(
            new[] { "1:crase", "2:sintaxe" },
            subject.Items.OrderBy(i => i.Position).Select(i => $"{i.Position}:{i.Topics.Single().Slug}").ToArray());
    }

    [TestMethod]
    public async Task ImportAsync_RunTwice_DoesNotDuplicate()
    {
        await ImportAsync(Edital("tj", "crase", "sintaxe"));
        var before = await CountRowsAsync();

        await ImportAsync(Edital("tj", "crase", "sintaxe"));

        Assert.AreEqual(before, await CountRowsAsync());
    }

    [TestMethod]
    public async Task ImportAsync_ChangedFile_UpdatesEditalAndTopicNames()
    {
        await ImportAsync(Edital("tj", "crase"));

        await using var db = CreateContext();
        await new EditalImporter(db).ImportAsync(
            [new("portugues", "Português", [new("crase", "Uso da crase")])],
            [Edital("tj", "crase") with { Name = "TJ retificado", ExamDate = new DateOnly(2027, 6, 14) }],
            Token);

        await using var check = CreateContext();
        var edital = await check.Editais.SingleAsync(Token);
        Assert.AreEqual("TJ retificado", edital.Name);
        Assert.AreEqual(new DateOnly(2027, 6, 14), edital.ExamDate);
        Assert.AreEqual("Uso da crase", (await check.Topics.SingleAsync(t => t.Slug == "crase", Token)).Name);
    }

    [TestMethod]
    public async Task ImportAsync_EditalAlreadyChosen_KeepsStudyGoal()
    {
        await ImportAsync(Edital("tj", "crase"));
        await using (var db = CreateContext())
        {
            db.StudyGoals.Add(new StudyGoal
            {
                User = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow },
                Edital = await db.Editais.SingleAsync(Token),
                UpdatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync(Token);
        }

        await ImportAsync(Edital("tj", "sintaxe"));

        await using var check = CreateContext();
        var goal = await check.StudyGoals.Include(g => g.Edital).SingleAsync(Token);
        Assert.AreEqual("tj", goal.Edital.Slug);
    }

    [TestMethod]
    public async Task ImportAsync_ItemRemovedFromFile_RemovesItKeepsTopic()
    {
        await ImportAsync(Edital("tj", "crase", "sintaxe"));

        await ImportAsync(Edital("tj", "crase"));

        await using var db = CreateContext();
        Assert.AreEqual(1, await db.Set<EditalItem>().CountAsync(Token));
        Assert.AreEqual(2, await db.Topics.CountAsync(Token));
    }

    [TestMethod]
    public async Task ImportAsync_UnknownTopic_WritesNothing()
    {
        var exception = await Assert.ThrowsExactlyAsync<ImportValidationException>(
            () => ImportAsync(Edital("ok", "crase"), Edital("tj", "craze")));

        await using var db = CreateContext();
        Assert.AreEqual(
            "tj: assunto \"craze\" não existe no catálogo",
            Assert.ContainsSingle(exception.Errors));
        Assert.AreEqual(0, await db.Editais.CountAsync(Token));
        Assert.AreEqual(0, await db.Topics.CountAsync(Token));
    }

    [TestMethod]
    public async Task ImportAsync_SameTopicInTwoEditais_SharesTopic()
    {
        await ImportAsync(Edital("tj", "crase"), Edital("trf", "crase"));

        await using var db = CreateContext();
        var topicIds = await db.Set<EditalItem>().SelectMany(i => i.Topics).Select(t => t.Id).ToListAsync(Token);
        Assert.HasCount(2, topicIds);
        Assert.HasCount(1, topicIds.Distinct());
    }

    private static EditalFile Edital(string slug, params string[] topics) =>
        new(slug, slug.ToUpperInvariant(), "Tribunal", "FGV", 2027, null,
        [
            new("portugues", "Português", 1m, 10, [.. topics.Select(t => new EditalItemFile($"Item {t}", [t]))]),
        ]);

    private AppDbContext CreateContext() => PostgresServer.CreateContext(_connectionString);

    private async Task<ImportSummary> ImportAsync(params EditalFile[] editais)
    {
        await using var db = CreateContext();
        return await new EditalImporter(db).ImportAsync(Catalog, editais, Token);
    }

    private async Task<(int, int, int, int, int)> CountRowsAsync()
    {
        await using var db = CreateContext();
        return (
            await db.Subjects.CountAsync(Token),
            await db.Topics.CountAsync(Token),
            await db.Editais.CountAsync(Token),
            await db.Set<EditalSubject>().CountAsync(Token),
            await db.Set<EditalItem>().CountAsync(Token));
    }
}

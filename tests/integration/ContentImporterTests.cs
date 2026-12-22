using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Data.Import;
using Passway.Domain.Import;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ContentImporterTests(TestContext testContext)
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
        var summary = await ImportAsync(ExamNotice("tj", "crase", "sintaxe"));

        await using var db = CreateContext();
        var examNotice = await db.ExamNotices
            .Include(e => e.Subjects).ThenInclude(s => s.Items).ThenInclude(i => i.Topics)
            .SingleAsync(Token);
        var subject = Assert.ContainsSingle(examNotice.Subjects);
        Assert.AreEqual(new ImportSummary(1, 2, 0), summary);
        CollectionAssert.AreEqual(
            new[] { "1:crase", "2:sintaxe" },
            subject.Items.OrderBy(i => i.Position).Select(i => $"{i.Position}:{i.Topics.Single().Slug}").ToArray());
    }

    [TestMethod]
    public async Task ImportAsync_RunTwice_DoesNotDuplicate()
    {
        await ImportAsync(ExamNotice("tj", "crase", "sintaxe"));
        var before = await CountRowsAsync();

        await ImportAsync(ExamNotice("tj", "crase", "sintaxe"));

        Assert.AreEqual(before, await CountRowsAsync());
    }

    [TestMethod]
    public async Task ImportAsync_ChangedFile_UpdatesExamNoticeAndTopicNames()
    {
        await ImportAsync(ExamNotice("tj", "crase"));

        await using var db = CreateContext();
        await new ContentImporter(db).ImportAsync(
            [new("portugues", "Português", [new("crase", "Uso da crase")])],
            [ExamNotice("tj", "crase") with { Name = "TJ retificado", ExamDate = new DateOnly(2027, 6, 14) }],
            [],
            Token);

        await using var check = CreateContext();
        var examNotice = await check.ExamNotices.SingleAsync(Token);
        Assert.AreEqual("TJ retificado", examNotice.Name);
        Assert.AreEqual(new DateOnly(2027, 6, 14), examNotice.ExamDate);
        Assert.AreEqual("Uso da crase", (await check.Topics.SingleAsync(t => t.Slug == "crase", Token)).Name);
    }

    [TestMethod]
    public async Task ImportAsync_ExamNoticeAlreadyChosen_KeepsStudyGoal()
    {
        await ImportAsync(ExamNotice("tj", "crase"));
        await using (var db = CreateContext())
        {
            db.StudyGoals.Add(new StudyGoal
            {
                User = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow },
                ExamNotice = await db.ExamNotices.SingleAsync(Token),
                UpdatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync(Token);
        }

        await ImportAsync(ExamNotice("tj", "sintaxe"));

        await using var check = CreateContext();
        var goal = await check.StudyGoals.Include(g => g.ExamNotice).SingleAsync(Token);
        Assert.AreEqual("tj", goal.ExamNotice.Slug);
    }

    [TestMethod]
    public async Task ImportAsync_ItemRemovedFromFile_RemovesItKeepsTopic()
    {
        await ImportAsync(ExamNotice("tj", "crase", "sintaxe"));

        await ImportAsync(ExamNotice("tj", "crase"));

        await using var db = CreateContext();
        Assert.AreEqual(1, await db.Set<ExamNoticeItem>().CountAsync(Token));
        Assert.AreEqual(2, await db.Topics.CountAsync(Token));
    }

    [TestMethod]
    public async Task ImportAsync_UnknownTopic_WritesNothing()
    {
        var exception = await Assert.ThrowsExactlyAsync<ImportValidationException>(
            () => ImportAsync(ExamNotice("ok", "crase"), ExamNotice("tj", "craze")));

        await using var db = CreateContext();
        Assert.AreEqual(
            "tj: assunto \"craze\" não existe no catálogo",
            Assert.ContainsSingle(exception.Errors));
        Assert.AreEqual(0, await db.ExamNotices.CountAsync(Token));
        Assert.AreEqual(0, await db.Topics.CountAsync(Token));
    }

    [TestMethod]
    public async Task ImportAsync_SameTopicInTwoExamNotices_SharesTopic()
    {
        await ImportAsync(ExamNotice("tj", "crase"), ExamNotice("trf", "crase"));

        await using var db = CreateContext();
        var topicIds = await db.Set<ExamNoticeItem>().SelectMany(i => i.Topics).Select(t => t.Id).ToListAsync(Token);
        Assert.HasCount(2, topicIds);
        Assert.HasCount(1, topicIds.Distinct());
    }

    private static ExamNoticeFile ExamNotice(string slug, params string[] topics) =>
        new(slug, slug.ToUpperInvariant(), "Tribunal", "FGV", 2027, null, new(210, null, 1m, null, []),
        [
            new("portugues", "Português", 1m, 10, [.. topics.Select(t => new ExamNoticeItemFile($"Item {t}", [t]))]),
        ]);

    private AppDbContext CreateContext() => PostgresServer.CreateContext(_connectionString);

    private async Task<ImportSummary> ImportAsync(params ExamNoticeFile[] examNotices)
    {
        await using var db = CreateContext();
        return await new ContentImporter(db).ImportAsync(Catalog, examNotices, [], Token);
    }

    private async Task<(int, int, int, int, int)> CountRowsAsync()
    {
        await using var db = CreateContext();
        return (
            await db.Subjects.CountAsync(Token),
            await db.Topics.CountAsync(Token),
            await db.ExamNotices.CountAsync(Token),
            await db.Set<ExamNoticeSubject>().CountAsync(Token),
            await db.Set<ExamNoticeItem>().CountAsync(Token));
    }
}

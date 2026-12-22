using Microsoft.EntityFrameworkCore;
using Npgsql;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class SchemaTests(TestContext testContext)
{
    [TestMethod]
    public async Task Topic_DuplicateSlug_IsRejectedByDatabase()
    {
        var ct = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(ct));
        var subject = new Subject { Slug = "portugues", Name = "Português" };
        db.Topics.AddRange(
            new Topic { Subject = subject, Slug = "crase", Name = "Crase" },
            new Topic { Subject = subject, Slug = "crase", Name = "Crase 2" });

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => db.SaveChangesAsync(ct));
    }

    [TestMethod]
    public async Task ExamNotice_InUseByStudyGoal_CannotBeDeleted()
    {
        var ct = testContext.CancellationToken;
        await using var db = PostgresServer.CreateContext(await PostgresServer.CreateDatabaseAsync(ct));
        db.StudyGoals.Add(new StudyGoal
        {
            User = new User { Email = "ana@example.com", CreatedAt = DateTimeOffset.UtcNow },
            ExamNotice = new ExamNotice
            {
                Slug = "exemplo",
                Name = "Exemplo",
                Organization = "Órgão",
                Board = "Cebraspe",
                Year = 2027,
            },
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync(ct);

        var exception = await Assert.ThrowsExactlyAsync<PostgresException>(
            () => db.ExamNotices.ExecuteDeleteAsync(ct));

        Assert.AreEqual(PostgresErrorCodes.ForeignKeyViolation, exception.SqlState);
    }
}

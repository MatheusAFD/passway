using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Passway.Data;

namespace Passway.Api;

internal static class UserLock
{
    /// <summary>Starts a transaction that makes requests of the same person take turns.</summary>
    public static async Task<IDbContextTransaction> BeginUserTransactionAsync(
        this AppDbContext db,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Users" WHERE "Id" = {userId} FOR NO KEY UPDATE""",
            cancellationToken);
        return transaction;
    }
}

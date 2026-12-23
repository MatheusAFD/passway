using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.AiAccounts;

internal static class AiProviderQueries
{
    public static Task<AiProvider?> GetAiProviderAsync(
        this AppDbContext db,
        Guid userId,
        CancellationToken cancellationToken) => db.Users
        .Where(user => user.Id == userId)
        .Select(user => user.AiProvider)
        .SingleAsync(cancellationToken);
}

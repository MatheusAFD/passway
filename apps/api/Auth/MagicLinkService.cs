using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Passway.Api.Email;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Auth;

internal sealed class MagicLinkService(
    AppDbContext db,
    IEmailSender emailSender,
    TimeProvider clock,
    IOptions<AuthOptions> options)
{
    private const int MaxUnusedLinksPerEmail = 3;

    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public async Task SendAsync(string email, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await db.LoginLinks.Where(link => link.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);

        var unusedLinks = await db.LoginLinks.CountAsync(
            link => link.Email == email && link.ConsumedAt == null,
            cancellationToken);
        if (unusedLinks >= MaxUnusedLinksPerEmail)
        {
            return;
        }

        var (token, hash) = LoginToken.Create();
        var link = new LoginLink
        {
            Email = email,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = now + Lifetime,
        };
        db.LoginLinks.Add(link);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            await emailSender.SendAsync(
                email,
                "Seu link para entrar no Passway",
                $"""
                Oi! Para entrar no Passway, abra este link:

                {options.Value.WebBaseUrl}/auth/verify#token={token}

                Ele vale por {Lifetime.TotalMinutes} minutos e só funciona uma vez.
                Se não foi você que pediu, pode ignorar este e-mail.
                """,
                cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            db.LoginLinks.Remove(link);
            await db.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<User?> ConsumeAsync(string token, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var hash = LoginToken.Hash(token);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var consumedLinks = await db.LoginLinks
            .Where(link => link.TokenHash == hash && link.ConsumedAt == null && link.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(link => link.ConsumedAt, now), cancellationToken);
        if (consumedLinks == 0)
        {
            return null;
        }

        var email = await db.LoginLinks
            .Where(link => link.TokenHash == hash)
            .Select(link => link.Email)
            .SingleAsync(cancellationToken);
        await db.LoginLinks
            .Where(link => link.Email == email && link.ConsumedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(link => link.ConsumedAt, now), cancellationToken);

        // Two links for a new email can be used at the same time; the unique index picks one account.
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "Users" ("Id", "Email", "CreatedAt")
            VALUES ({Guid.CreateVersion7()}, {email}, {now})
            ON CONFLICT ("Email") DO NOTHING
            """,
            cancellationToken);
        var user = await db.Users.AsNoTracking().SingleAsync(user => user.Email == email, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return user;
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Passway.Api.Email;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Auth;

internal sealed partial class MagicLinkService(
    AppDbContext db,
    IEmailSender emailSender,
    TimeProvider clock,
    IOptions<AuthOptions> options,
    ILogger<MagicLinkService> logger)
{
    private const int MaxUnusedLinksPerEmail = 3;

    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    private static readonly TimeSpan MaxSendingTime = TimeSpan.FromSeconds(15);

    public async Task<bool> SendAsync(string email, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        await db.LoginLinks.Where(link => link.ExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);

        if (await AddLinkAsync(email, now, cancellationToken) is not var (link, token))
        {
            return true;
        }

        using var timeLimit = new CancellationTokenSource(MaxSendingTime, clock);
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
                timeLimit.Token);
            return true;
        }
        catch (Exception exception)
        {
            LogFailure(exception.GetType().Name);
            db.LoginLinks.Remove(link);
            await db.SaveChangesAsync(CancellationToken.None);
            return false;
        }
    }

    public async Task<User?> ConsumeAsync(string token, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var hash = LoginToken.Hash(token);
        var email = await db.LoginLinks
            .Where(link => link.TokenHash == hash)
            .Select(link => link.Email)
            .SingleOrDefaultAsync(cancellationToken);
        if (email is null)
        {
            return null;
        }

        await using var transaction = await BeginEmailTransactionAsync(email, cancellationToken);
        var consumedLinks = await db.LoginLinks
            .Where(link => link.TokenHash == hash && link.ConsumedAt == null && link.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(link => link.ConsumedAt, now), cancellationToken);
        if (consumedLinks == 0)
        {
            return null;
        }

        await db.LoginLinks
            .Where(link => link.Email == email && link.ConsumedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(link => link.ConsumedAt, now), cancellationToken);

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

    private async Task<(LoginLink Link, string Token)?> AddLinkAsync(
        string email,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var transaction = await BeginEmailTransactionAsync(email, cancellationToken);
        var unusedLinks = await db.LoginLinks.CountAsync(
            link => link.Email == email && link.ConsumedAt == null,
            cancellationToken);
        if (unusedLinks >= MaxUnusedLinksPerEmail)
        {
            return null;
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
        await transaction.CommitAsync(cancellationToken);
        return (link, token);
    }

    private async Task<IDbContextTransaction> BeginEmailTransactionAsync(
        string email,
        CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({email}, 0))",
            cancellationToken);
        return transaction;
    }

    [LoggerMessage(LogLevel.Warning, "The login e-mail could not be sent: {Failure}.")]
    private partial void LogFailure(string failure);
}

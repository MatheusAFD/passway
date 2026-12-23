using System.Text.Json;

namespace Passway.Api.AiAccounts;

internal sealed class ClaudeAccount(ICommandRunner commands) : IAiAccount
{
    private static readonly Command StatusCommand = new("claude", ["auth", "status"]);

    public async Task<AiAccountStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var command = commands.Start(StatusCommand);
            command.CloseInput();
            var lines = await command.ReadLinesAsync(cancellationToken).ToListAsync(cancellationToken);
            return ReadStatus(string.Join('\n', lines));
        }
        catch (CommandNotInstalledException)
        {
            return AiAccountStatus.NotInstalled;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return AiAccountStatus.SignedOut;
        }
    }

    private static AiAccountStatus ReadStatus(string output) => ParseLogin(output) switch
    {
        null or { LoggedIn: false } => AiAccountStatus.SignedOut,
        { AuthMethod: "claude.ai", ApiProvider: "firstParty" } => AiAccountStatus.Connected,
        _ => AiAccountStatus.NotSubscription,
    };

    private static ClaudeLogin? ParseLogin(string output)
    {
        try
        {
            return JsonSerializer.Deserialize<ClaudeLogin>(output, JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ClaudeLogin(bool LoggedIn, string? AuthMethod, string? ApiProvider);
}

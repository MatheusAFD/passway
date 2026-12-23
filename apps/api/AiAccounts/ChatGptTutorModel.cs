using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal sealed class ChatGptTutorModel(
    ICommandRunner commands,
    TutorToolSessions sessions,
    IOptions<TutorOptions> options) : ITutorModel
{
    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var session = prompt.Tools.Count == 0 ? null : sessions.Open(prompt.Tools);
        await using var codex = await ConnectAsync(session?.Token, cancellationToken);
        var reply = await AskAsync(codex, prompt);
        while (!reply.IsFinished)
        {
            if (reply.Receive(await codex.ReadNotificationAsync()) is { } modelEvent)
            {
                yield return modelEvent;
            }
        }
    }

    private async Task<CodexAppServer> ConnectAsync(string? toolsToken, CancellationToken cancellationToken)
    {
        try
        {
            return await CodexAppServer.StartAsync(commands, toolsToken, cancellationToken);
        }
        catch (CommandNotInstalledException)
        {
            throw new TutorModelException(TutorFailure.AccountNotConnected);
        }
    }

    private async Task<CodexReply> AskAsync(CodexAppServer codex, TutorPrompt prompt)
    {
        if (await codex.ReadAccountStatusAsync() != AiAccountStatus.Connected)
        {
            throw new TutorModelException(TutorFailure.AccountNotConnected);
        }

        var personal = await codex.RequestAsync<CodexConfigResult>("config/read", new { });
        var started = await codex.RequestAsync<CodexThreadResult>(
            "thread/start",
            CodexIsolation.CreateThread(prompt, personal.Config.Servers?.Keys ?? [], options.Value.ToolsUrl));
        await codex.RequestAsync<JsonElement>("turn/start", new
        {
            threadId = started.Thread.Id,
            input = new[] { new { type = "text", text = TutorTranscript.Build(prompt) } },
            effort = "low",
        });
        return new CodexReply(prompt.Tools, started.Model);
    }
}

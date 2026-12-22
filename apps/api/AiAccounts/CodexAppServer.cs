using System.Text.Json;
using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal sealed class CodexAppServer : IAsyncDisposable
{
    private const string RemoteControlVariable = "CODEX_INTERNAL_APP_SERVER_REMOTE_CONTROL_DISABLED";

    private const int RefusedCode = -32601;

    private readonly IRunningCommand _command;

    private readonly IAsyncEnumerator<string> _lines;

    private readonly CancellationToken _cancellationToken;

    private readonly Queue<CodexMessage> _waiting = new();

    private int _lastId;

    private CodexAppServer(IRunningCommand command, CancellationToken cancellationToken)
    {
        _command = command;
        _cancellationToken = cancellationToken;
        _lines = command.ReadLinesAsync(cancellationToken).GetAsyncEnumerator(cancellationToken);
    }

    public static async Task<CodexAppServer> StartAsync(
        ICommandRunner commands,
        string? toolsToken,
        CancellationToken cancellationToken)
    {
        var environment = new Dictionary<string, string> { [RemoteControlVariable] = "1" };
        if (toolsToken is not null)
        {
            environment[CodexIsolation.TokenVariable] = toolsToken;
        }

        var command = commands.Start(new Command("codex", CodexIsolation.Arguments) { Environment = environment });
        var server = new CodexAppServer(command, cancellationToken);
        try
        {
            await server.InitializeAsync();
            return server;
        }
        catch
        {
            await server.DisposeAsync();
            throw;
        }
    }

    public async Task<AiAccountStatus> ReadAccountStatusAsync()
    {
        var result = await RequestAsync<CodexAccountResult>("account/read", new { });
        return result.Account?.Type switch
        {
            null => AiAccountStatus.SignedOut,
            "chatgpt" => AiAccountStatus.Connected,
            _ => AiAccountStatus.NotSubscription,
        };
    }

    public async Task<TResult> RequestAsync<TResult>(string method, object parameters)
    {
        var id = ++_lastId;
        await SendAsync(new { id, method, @params = parameters });
        while (true)
        {
            var message = await ReadAsync();
            if (!message.Answers(id))
            {
                _waiting.Enqueue(message);
                continue;
            }

            return message.Error is null
                ? Read<TResult>(message.Result)
                : throw new TutorModelException(TutorFailure.Interrupted);
        }
    }

    public async Task<CodexMessage> ReadNotificationAsync() =>
        _waiting.TryDequeue(out var message) ? message : await ReadAsync();

    public static T Read<T>(JsonElement json) =>
        json.Deserialize<T>(JsonSerializerOptions.Web) ?? throw new TutorModelException(TutorFailure.Interrupted);

    public async ValueTask DisposeAsync()
    {
        await _command.DisposeAsync();
        await _lines.DisposeAsync();
    }

    private async Task InitializeAsync()
    {
        await RequestAsync<JsonElement>("initialize", new
        {
            clientInfo = new { name = "passway", version = "1.0.0" },
            capabilities = new { experimentalApi = true },
        });
        await SendAsync(new { method = "initialized" });
    }

    private async Task<CodexMessage> ReadAsync()
    {
        while (await _lines.MoveNextAsync())
        {
            var message = JsonSerializer.Deserialize<CodexMessage>(_lines.Current, JsonSerializerOptions.Web)!;
            if (!message.IsRequest)
            {
                return message;
            }

            await RefuseAsync(message);
        }

        throw new TutorModelException(TutorFailure.Interrupted);
    }

    private Task RefuseAsync(CodexMessage request) => SendAsync(new
    {
        id = request.Id,
        error = new { code = RefusedCode, message = "Passway never grants this." },
    });

    private Task SendAsync(object message) =>
        _command.WriteLineAsync(JsonSerializer.Serialize(message, JsonSerializerOptions.Web), _cancellationToken);
}

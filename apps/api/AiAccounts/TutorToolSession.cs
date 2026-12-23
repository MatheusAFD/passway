using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

public sealed class TutorToolSession : IAsyncDisposable
{
    public const string ServerName = "passway";

    private const int MaxLookups = 6;

    private readonly SemaphoreSlim _turn = new(initialCount: 1, maxCount: 1);

    private readonly Action _forget;

    private int _lookups;

    private volatile bool _isClosed;

    internal TutorToolSession(string token, IReadOnlyList<TutorTool> tools, Action forget)
    {
        Token = token;
        Tools = tools;
        _forget = forget;
    }

    public string Token { get; }

    internal IReadOnlyList<TutorTool> Tools { get; }

    public async ValueTask DisposeAsync()
    {
        _forget();
        _isClosed = true;
        await _turn.WaitAsync();
        _turn.Release();
    }

    internal async Task<TutorToolAnswer> RunAsync(
        string name,
        TutorToolInput input,
        CancellationToken cancellationToken)
    {
        var tool = Tools.SingleOrDefault(tool => tool.Name == name);
        if (tool is null)
        {
            return TutorToolAnswer.Refuse("Essa consulta não existe.");
        }

        await _turn.WaitAsync(cancellationToken);
        try
        {
            if (_isClosed)
            {
                return TutorToolAnswer.Refuse("Esta resposta já terminou.");
            }

            if (_lookups == MaxLookups)
            {
                return TutorToolAnswer.Refuse(
                    "Você já fez todas as consultas permitidas. Responda com o que já tem.");
            }

            _lookups++;
            return new TutorToolAnswer(await tool.RunAsync(input, cancellationToken), IsError: false);
        }
        finally
        {
            _turn.Release();
        }
    }
}

internal sealed record TutorToolAnswer(string Text, bool IsError)
{
    public static TutorToolAnswer Refuse(string text) => new(text, IsError: true);
}

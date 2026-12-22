using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

internal sealed class TutorToolSessions
{
    public TutorToolSession Open(IReadOnlyList<TutorTool> tools) => throw new NotImplementedException();
}

internal sealed class TutorToolSession(string token) : IAsyncDisposable
{
    public const string ServerName = "passway";

    public string Token => token;

    public ValueTask DisposeAsync() => throw new NotImplementedException();
}

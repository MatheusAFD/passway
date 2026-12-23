using System.Collections.Concurrent;
using Passway.Api.Auth;
using Passway.Api.Tutor;

namespace Passway.Api.AiAccounts;

public sealed class TutorToolSessions
{
    private readonly ConcurrentDictionary<string, TutorToolSession> _sessions = new();

    public TutorToolSession Open(IReadOnlyList<TutorTool> tools)
    {
        var (token, hash) = LoginToken.Create();
        var key = Convert.ToHexString(hash);
        var session = new TutorToolSession(token, tools, () => _sessions.TryRemove(key, out _));
        _sessions[key] = session;
        return session;
    }

    internal TutorToolSession? Find(string token) =>
        _sessions.GetValueOrDefault(Convert.ToHexString(LoginToken.Hash(token)));
}

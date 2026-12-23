using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;

namespace Passway.Integration.Tests;

public sealed class McpTutorModel(
    TutorToolSessions sessions,
    Func<HttpClient> createClient,
    string tool,
    object input) : ITutorModel
{
    public async IAsyncEnumerable<TutorModelEvent> ReplyAsync(
        TutorPrompt prompt,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        await using var session = sessions.Open(prompt.Tools);
        using var client = createClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        var response = await client.PostAsJsonAsync(
            "/mcp/tutor",
            new { jsonrpc = "2.0", id = 1, method = "tools/call", @params = new { name = tool, arguments = input } },
            cancellationToken);
        response.EnsureSuccessStatusCode();
        var answer = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        yield return new TutorModelText(answer.GetProperty("result").GetProperty("content")[0].GetProperty("text").GetString()!);
    }
}

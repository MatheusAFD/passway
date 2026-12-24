using System.Net.Http.Json;

namespace Passway.Integration.Tests;

internal static class IdempotentRequests
{
    public const string AnswersUrl = "/api/practice/answers";

    public static async Task<HttpResponseMessage> PostWithKeyAsync(
        this HttpClient client,
        string url,
        object body,
        CancellationToken cancellationToken,
        Guid? key = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", $"{key ?? Guid.NewGuid()}");
        return await client.SendAsync(request, cancellationToken);
    }
}

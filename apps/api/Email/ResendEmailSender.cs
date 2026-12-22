using System.Net.Http.Headers;
using Microsoft.Extensions.Options;

namespace Passway.Api.Email;

public sealed class ResendEmailSender(HttpClient client, IOptions<EmailOptions> options) : IEmailSender
{
    private static readonly Uri Endpoint = new("https://api.resend.com/emails");

    public async Task SendAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.ResendApiKey);
        // Resend answers 403 to requests without a User-Agent, and HttpClient sends none by default.
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("passway", "1.0"));
        request.Content = JsonContent.Create(new
        {
            from = options.Value.From,
            to = recipient,
            subject,
            text = body,
        });

        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}

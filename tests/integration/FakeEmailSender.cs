using System.Collections.Concurrent;
using Passway.Api.Email;

namespace Passway.Integration.Tests;

public sealed record SentEmail(string To, string Subject, string Body)
{
    public string Token => Body.Split("/auth/verify#token=")[1].Split('\n')[0].Trim();
}

public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<SentEmail> _sent = new();

    public IReadOnlyCollection<SentEmail> Sent => _sent;

    public bool IsDown { get; set; }

    public Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        if (IsDown)
        {
            throw new HttpRequestException("The e-mail provider is down.");
        }

        _sent.Enqueue(new SentEmail(recipient, subject, body));
        return Task.CompletedTask;
    }
}

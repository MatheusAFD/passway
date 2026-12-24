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

    public TaskCompletionSource? Answer { get; set; }

    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task SendAsync(string recipient, string subject, string body, CancellationToken cancellationToken)
    {
        if (IsDown)
        {
            throw new HttpRequestException($"The mailbox {recipient} is unavailable.");
        }

        Started.TrySetResult();
        if (Answer is not null)
        {
            await Answer.Task.WaitAsync(cancellationToken);
        }

        _sent.Enqueue(new SentEmail(recipient, subject, body));
    }
}

using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace Passway.Api.Email;

internal sealed class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender
{
    public async Task SendAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        using var client = new SmtpClient(options.Value.SmtpHost, options.Value.SmtpPort);
        using var message = new MailMessage(options.Value.From, recipient, subject, body);
        await client.SendMailAsync(message, cancellationToken);
    }
}

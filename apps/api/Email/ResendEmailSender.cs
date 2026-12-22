using Microsoft.Extensions.Options;
using Resend;

namespace Passway.Api.Email;

internal sealed class ResendEmailSender(IResend resend, IOptions<EmailOptions> options) : IEmailSender
{
    public async Task SendAsync(
        string recipient,
        string subject,
        string body,
        CancellationToken cancellationToken)
    {
        var message = new EmailMessage
        {
            From = options.Value.From,
            To = recipient,
            Subject = subject,
            TextBody = body,
        };

        try
        {
            await resend.EmailSendAsync(message, cancellationToken);
        }
        catch (ResendException exception)
        {
            throw new HttpRequestException(
                $"Sending through Resend failed: {exception.ErrorType}.",
                exception.InnerException,
                exception.StatusCode);
        }
    }
}

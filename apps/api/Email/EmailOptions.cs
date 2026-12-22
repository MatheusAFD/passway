namespace Passway.Api.Email;

public enum EmailProvider
{
    Smtp,
    Resend,
}

public sealed class EmailOptions
{
    public const string Section = "Email";

    public EmailProvider Provider { get; init; } = EmailProvider.Resend;

    public string From { get; init; } = string.Empty;

    public string ResendApiKey { get; init; } = string.Empty;

    public string SmtpHost { get; init; } = "localhost";

    public int SmtpPort { get; init; } = 1025;
}

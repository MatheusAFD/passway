using Resend;

namespace Passway.Api.Email;

internal static class EmailExtensions
{
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailOptions.Section);
        services.AddOptions<EmailOptions>()
            .Bind(section)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.From),
                "Email:From must have the sender of the login e-mail.")
            .Validate(
                options => options.Provider != EmailProvider.Resend || !string.IsNullOrWhiteSpace(options.ResendApiKey),
                "Email:ResendApiKey must have the Resend key.")
            .ValidateOnStart();

        if (section.GetValue(nameof(EmailOptions.Provider), EmailProvider.Resend) == EmailProvider.Smtp)
        {
            services.AddTransient<IEmailSender, SmtpEmailSender>();
        }
        else
        {
            services.AddResend(resend =>
                resend.ApiToken = section.GetValue(nameof(EmailOptions.ResendApiKey), string.Empty));
            services.AddTransient<IEmailSender, ResendEmailSender>();
        }

        return services;
    }
}

using Resend;

namespace Passway.Api.Email;

internal static class EmailExtensions
{
    public static IServiceCollection AddEmail(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailOptions.Section);
        services.Configure<EmailOptions>(section);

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

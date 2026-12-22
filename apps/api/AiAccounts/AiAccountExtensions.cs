using Passway.Api.Tutor;
using Passway.Data.Entities;

namespace Passway.Api.AiAccounts;

internal static class AiAccountExtensions
{
    public static IServiceCollection AddAiAccounts(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<AiAccountService>();
        services.AddSingleton<TutorToolSessions>();
        var provider = configuration
            .GetSection(TutorOptions.Section)
            .GetValue(nameof(TutorOptions.Provider), TutorProvider.Anthropic);
        if (provider != TutorProvider.Subscription)
        {
            return services;
        }

        services.AddSingleton<ICommandRunner, CommandRunner>();
        services.AddKeyedTransient<IAiAccount, ClaudeAccount>(AiProvider.Claude);
        services.AddKeyedTransient<IAiAccount, ChatGptAccount>(AiProvider.ChatGpt);
        services.AddKeyedTransient<ITutorModel, ClaudeTutorModel>(AiProvider.Claude);
        services.AddKeyedTransient<ITutorModel, ChatGptTutorModel>(AiProvider.ChatGpt);
        services.AddScoped<ITutorModel, SubscriptionTutorModel>();
        return services;
    }
}

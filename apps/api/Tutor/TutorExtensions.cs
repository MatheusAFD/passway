namespace Passway.Api.Tutor;

internal static class TutorExtensions
{
    public static IServiceCollection AddTutor(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(TutorOptions.Section);
        services.AddOptions<TutorOptions>()
            .Bind(section)
            .Validate(
                options => options.Provider != TutorProvider.Anthropic
                    || !string.IsNullOrWhiteSpace(options.AnthropicApiKey),
                "Tutor:AnthropicApiKey must have the Anthropic key.")
            .Validate<IHostEnvironment>(
                (options, environment) => options.Provider != TutorProvider.Subscription
                    || environment.IsDevelopment(),
                "Tutor:Provider can only be Subscription on your own computer, in development.")
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Model),
                "Tutor:Model must have the name of the model.")
            .Validate(
                options => options.TurnsPerMinute > 0,
                "Tutor:TurnsPerMinute must be greater than zero.")
            .Validate(
                options => options.TurnsPerDay > 0,
                "Tutor:TurnsPerDay must be greater than zero.")
            .ValidateOnStart();
        services.AddScoped<TutorTurnRunner>();
        services.AddScoped<TutorService>();

        switch (section.GetValue(nameof(TutorOptions.Provider), TutorProvider.Anthropic))
        {
            case TutorProvider.Sample:
                services.AddTransient<ITutorModel, SampleTutorModel>();
                break;
            case TutorProvider.Anthropic:
                services.AddHttpClient<ITutorModel, AnthropicTutorModel>();
                break;
        }

        return services;
    }
}

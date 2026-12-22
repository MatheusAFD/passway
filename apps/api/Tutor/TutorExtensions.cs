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

        if (section.GetValue(nameof(TutorOptions.Provider), TutorProvider.Anthropic) == TutorProvider.Sample)
        {
            services.AddTransient<ITutorModel, SampleTutorModel>();
        }
        else
        {
            services.AddHttpClient<ITutorModel, AnthropicTutorModel>();
        }

        return services;
    }
}

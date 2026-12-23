namespace Passway.Api.Radar;

internal static class RadarExtensions
{
    public static IServiceCollection AddRadar(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RadarOptions>()
            .Bind(configuration.GetSection(RadarOptions.Section))
            .Validate(
                options => options.SearchesPerDay > 0,
                "Radar:SearchesPerDay must be greater than zero.")
            .ValidateOnStart();
        services.AddScoped<ContestSearcher>();
        services.AddScoped<RadarService>();
        return services;
    }
}

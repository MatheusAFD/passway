using Microsoft.AspNetCore.Cors.Infrastructure;

namespace Passway.Api;

internal static class CorsExtensions
{
    private const string AllowedOriginsKey = "AllowedOrigins";

    public static IServiceCollection AddWebCors(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = (configuration.GetSection(AllowedOriginsKey).Get<string[]>() ?? [])
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .ToArray();

        services.AddOptions<CorsOptions>()
            .Validate(_ => allowedOrigins.Length > 0, "AllowedOrigins:0 must have the address of the site.")
            .ValidateOnStart();

        return services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(allowedOrigins)
            .WithHeaders("Content-Type")
            .WithMethods("GET", "POST", "PUT", "DELETE")
            .AllowCredentials()));
    }
}

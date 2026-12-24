using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Passway.Data;

namespace Passway.Api;

internal static class DatabaseExtensions
{
    private const int CommandTimeoutSeconds = 10;

    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration.GetSection(DatabaseOptions.Section))
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.Default),
                "ConnectionStrings:Default must have the PostgreSQL connection string.")
            .ValidateOnStart();

        return services.AddDbContext<AppDbContext>((provider, options) =>
            options.UseNpgsql(
                provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.Default,
                npgsql => npgsql.CommandTimeout(CommandTimeoutSeconds)));
    }
}

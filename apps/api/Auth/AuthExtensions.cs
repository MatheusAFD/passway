using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Passway.Data;

namespace Passway.Api.Auth;

internal static class AuthExtensions
{
    public const string RateLimitPolicy = "login";

    private const string SessionCookieName = "__Host-passway";

    private const string UnknownIpAddress = "unknown";

    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(14);

    private static readonly TimeSpan RateLimitWindow = TimeSpan.FromMinutes(1);

    public static IServiceCollection AddMagicLinkAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<AuthOptions>()
            .Bind(configuration.GetSection(AuthOptions.Section))
            .Validate(
                options => IsWebAddress(options.WebBaseUrl),
                "Auth:WebBaseUrl must have the full address of the site, such as https://example.com.")
            .Validate(
                options => options.RequestsPerMinute > 0,
                "Auth:RequestsPerMinute must be greater than zero.")
            .ValidateOnStart();
        services.AddScoped<MagicLinkService>();

        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = SessionCookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.Path = "/";
                options.ExpireTimeSpan = SessionLifetime;
                options.SlidingExpiration = true;
                options.Events.OnValidatePrincipal = RejectDeletedAccountAsync;
                options.Events.OnRedirectToLogin = context => Reject(context, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => Reject(context, StatusCodes.Status403Forbidden);
            });
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? UnknownIpAddress,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = context.RequestServices
                        .GetRequiredService<IOptions<AuthOptions>>().Value.RequestsPerMinute,
                    Window = RateLimitWindow,
                }));
        });

        return services;
    }

    private static bool IsWebAddress(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static async Task RejectDeletedAccountAsync(CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var userId = context.Principal!.GetUserId();
        if (!await db.Users.AnyAsync(user => user.Id == userId, context.HttpContext.RequestAborted))
        {
            context.RejectPrincipal();
        }
    }

    private static Task Reject(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
    {
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}

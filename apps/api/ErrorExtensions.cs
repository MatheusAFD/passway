using System.Data.Common;

namespace Passway.Api;

internal static class ErrorExtensions
{
    public static IServiceCollection AddJsonErrors(this IServiceCollection services)
    {
        services.AddProblemDetails();
        return services.AddSingleton<IProblemDetailsWriter, JsonProblemDetailsWriter>();
    }

    public static void UseJsonErrors(this IApplicationBuilder app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            StatusCodeSelector = exception => exception switch
            {
                BadHttpRequestException badRequest => badRequest.StatusCode,
                _ when IsDatabaseUnavailable(exception) => StatusCodes.Status503ServiceUnavailable,
                _ => StatusCodes.Status500InternalServerError,
            },
        });
        app.UseStatusCodePages();
    }

    private static bool IsDatabaseUnavailable(Exception? exception) =>
        exception is DbException { IsTransient: true }
        || (exception is not null && IsDatabaseUnavailable(exception.InnerException));
}

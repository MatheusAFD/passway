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
            StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
                ? badRequest.StatusCode
                : StatusCodes.Status500InternalServerError,
        });
        app.UseStatusCodePages();
    }
}

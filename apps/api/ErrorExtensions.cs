namespace Passway.Api;

internal static class ErrorExtensions
{
    public static IServiceCollection AddJsonErrors(this IServiceCollection services)
    {
        services.AddProblemDetails();
        // The default writer sends plain text when the Accept header does not allow JSON.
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

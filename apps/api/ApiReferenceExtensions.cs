using Scalar.AspNetCore;

namespace Passway.Api;

internal static class ApiReferenceExtensions
{
    public static void MapApiReference(this IEndpointRouteBuilder app)
    {
        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference(options => options
            .WithTitle("Passway API")
            .DisableTelemetry()
            .DisableAgent()
            .HideDeveloperTools()
            .HideClientButton()
            .HideOpenInAiLinks()).AllowAnonymous();
    }
}

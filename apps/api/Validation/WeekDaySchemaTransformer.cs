using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Passway.Api.Validation;

internal sealed class WeekDaySchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.JsonTypeInfo.Type == typeof(DayOfWeek))
        {
            schema.Enum = [.. Enum.GetNames<DayOfWeek>().Select(name => JsonValue.Create(name))];
        }

        return Task.CompletedTask;
    }
}

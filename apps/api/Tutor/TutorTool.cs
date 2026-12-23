using System.Text.Json;
using Passway.Data.Entities;

namespace Passway.Api.Tutor;

public sealed record TutorTool(
    string Name,
    string Description,
    TutorSource? Source,
    IReadOnlyList<TutorToolParameter> Parameters,
    Func<TutorToolInput, CancellationToken, Task<string>> RunAsync);

public sealed record TutorToolParameter(string Name, string Type, string Description);

public sealed class TutorToolInput(IReadOnlyDictionary<string, JsonElement> values)
{
    public static readonly TutorToolInput Empty = new(new Dictionary<string, JsonElement>());

    public string? GetString(string name) =>
        values.TryGetValue(name, out var value)
        && value.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;

    public bool? GetBoolean(string name) =>
        values.TryGetValue(name, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;

    public int? GetInt32(string name) =>
        values.TryGetValue(name, out var value)
        && value.ValueKind == JsonValueKind.Number
        && value.TryGetInt32(out var number)
            ? number
            : null;
}

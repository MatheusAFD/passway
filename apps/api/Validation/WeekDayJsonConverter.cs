using System.Text.Json;
using System.Text.Json.Serialization;

namespace Passway.Api.Validation;

internal sealed class WeekDayJsonConverter : JsonConverter<DayOfWeek>
{
    private static readonly string[] Names = Enum.GetNames<DayOfWeek>();

    public override DayOfWeek Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var name = reader.GetString();
        return Names.Contains(name) ? Enum.Parse<DayOfWeek>(name!) : throw new JsonException();
    }

    public override void Write(Utf8JsonWriter writer, DayOfWeek value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}

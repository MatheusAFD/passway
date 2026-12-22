using System.Text.Json.Serialization;

namespace Passway.Data.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<StudySessionKind>))]
public enum StudySessionKind
{
    Study,
    Review,
}

using System.Text.Json.Serialization;

namespace Passway.Domain.StudyPlans;

[JsonConverter(typeof(JsonStringEnumConverter<StudyPriority>))]
public enum StudyPriority
{
    Normal,
    High,
}

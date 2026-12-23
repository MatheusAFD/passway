using System.Text.Json.Serialization;

namespace Passway.Domain.StudyPlans;

[JsonConverter(typeof(JsonStringEnumConverter<TopicReason>))]
public enum TopicReason
{
    NotPracticed,
    HasMistakes,
    ExamWeight,
}

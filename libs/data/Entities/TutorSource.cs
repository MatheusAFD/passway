using System.Text.Json.Serialization;

namespace Passway.Data.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<TutorSource>))]
public enum TutorSource
{
    ExamNotice,
    Progress,
    StudyWeek,
    Questions,
    MockExams,
    Conversations,
    Radar,
}

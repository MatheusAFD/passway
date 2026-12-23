using System.Text.Json.Serialization;

namespace Passway.Domain.StudyPlans;

[JsonConverter(typeof(JsonStringEnumConverter<StudyNowCase>))]
public enum StudyNowCase
{
    ContinueMockExam,
    ContinueSession,
    PlannedSession,
    EarlierSession,
    DoneForToday,
    NothingPlanned,
    NoExamNotice,
}

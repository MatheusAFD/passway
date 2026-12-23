using System.Text.Json.Serialization;

namespace Passway.Domain.StudyPlans;

[JsonConverter(typeof(JsonStringEnumConverter<StudyNowReason>))]
public enum StudyNowReason
{
    MockExamRunning,
    SessionStarted,
    PlannedNow,
    PlannedLater,
    PlannedEarlier,
    AllDone,
    FreeDay,
    NoRoutine,
    WeekNotPlanned,
    NoExamNotice,
    ExamPassed,
}

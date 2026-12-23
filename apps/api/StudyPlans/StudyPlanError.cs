using System.Text.Json.Serialization;

namespace Passway.Api.StudyPlans;

[JsonConverter(typeof(JsonStringEnumConverter<StudyPlanError>))]
internal enum StudyPlanError
{
    NoExamNotice,
    NoRoutine,
    ExamPassed,
}

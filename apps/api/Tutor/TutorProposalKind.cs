using System.Text.Json.Serialization;

namespace Passway.Api.Tutor;

[JsonConverter(typeof(JsonStringEnumConverter<TutorProposalKind>))]
internal enum TutorProposalKind
{
    DayOff,
    StudySession,
}

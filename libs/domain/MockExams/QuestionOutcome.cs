using System.Text.Json.Serialization;

namespace Passway.Domain.MockExams;

[JsonConverter(typeof(JsonStringEnumConverter<QuestionOutcome>))]
public enum QuestionOutcome
{
    Correct,
    Wrong,
    Blank,
    Voided,
}

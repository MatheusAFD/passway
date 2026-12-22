using System.Text.Json.Serialization;

namespace Passway.Domain.Exams;

[JsonConverter(typeof(JsonStringEnumConverter<QuestionType>))]
public enum QuestionType
{
    TrueFalse,
    MultipleChoice,
}

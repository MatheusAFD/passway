using System.Text.Json.Serialization;

namespace Rumo.Domain.Exams;

[JsonConverter(typeof(JsonStringEnumConverter<QuestionType>))]
public enum QuestionType
{
    TrueFalse,
    MultipleChoice,
}

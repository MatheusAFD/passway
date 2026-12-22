using System.Text.Json.Serialization;

namespace Passway.Data.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<MockExamKind>))]
public enum MockExamKind
{
    FullExam,
    ShortExam,
}

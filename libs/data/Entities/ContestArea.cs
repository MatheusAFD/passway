using System.Text.Json.Serialization;

namespace Passway.Data.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<ContestArea>))]
public enum ContestArea
{
    Any,
    Courts,
    Administrative,
    Police,
    Tax,
    Education,
    Health,
    Banking,
    Technology,
}

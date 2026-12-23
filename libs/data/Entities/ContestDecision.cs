using System.Text.Json.Serialization;

namespace Passway.Data.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<ContestDecision>))]
public enum ContestDecision
{
    Interested,
    Dismissed,
}

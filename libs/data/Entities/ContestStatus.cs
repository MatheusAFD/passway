using System.Text.Json.Serialization;

namespace Passway.Data.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<ContestStatus>))]
public enum ContestStatus
{
    Open,
    Announced,
    Expected,
}

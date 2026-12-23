using System.Text.Json.Serialization;

namespace Passway.Data.Entities;

[JsonConverter(typeof(JsonStringEnumConverter<ContestRegion>))]
public enum ContestRegion
{
    BR,
    AC,
    AL,
    AP,
    AM,
    BA,
    CE,
    DF,
    ES,
    GO,
    MA,
    MT,
    MS,
    MG,
    PA,
    PB,
    PR,
    PE,
    PI,
    RJ,
    RN,
    RS,
    RO,
    RR,
    SC,
    SP,
    SE,
    TO,
}

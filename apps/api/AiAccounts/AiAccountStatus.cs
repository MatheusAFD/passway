using System.Text.Json.Serialization;

namespace Passway.Api.AiAccounts;

[JsonConverter(typeof(JsonStringEnumConverter<AiAccountStatus>))]
public enum AiAccountStatus
{
    NotInstalled,
    SignedOut,
    NotSubscription,
    Connected,
}

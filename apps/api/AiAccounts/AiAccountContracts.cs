using System.ComponentModel.DataAnnotations;
using Passway.Data.Entities;

namespace Passway.Api.AiAccounts;

public sealed record SelectAiAccountRequest([EnumDataType(typeof(AiProvider))] AiProvider Provider);

internal sealed record AiAccountsResponse(
    bool IsEnabled,
    AiProvider? Selected,
    IReadOnlyList<AiAccountResponse> Accounts);

internal sealed record AiAccountResponse(AiProvider Provider, AiAccountStatus Status);

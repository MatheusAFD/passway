using System.ComponentModel.DataAnnotations;
using Passway.Data.Entities;

namespace Passway.Api.Radar;

public sealed record SearchContestsRequest(
    [EnumDataType(typeof(ContestRegion))] ContestRegion Region,
    [EnumDataType(typeof(ContestArea))] ContestArea Area);

public sealed record DecideOnContestRequest(
    [EnumDataType(typeof(ContestDecision))] ContestDecision Decision);

internal sealed record RadarResponse(
    ContestRegion? Region,
    ContestArea? Area,
    DateTimeOffset? SearchedAt,
    IReadOnlyList<RadarContestResponse> Contests);

internal sealed record RadarContestResponse(
    Guid Id,
    string Name,
    string Organization,
    ContestRegion Region,
    ContestStatus Status,
    string? Board,
    DateOnly? RegistrationEndsOn,
    bool IsRegistrationOver,
    int? Vacancies,
    string? Salary,
    string SourceUrl,
    bool IsSourceOfficial,
    ContestDecision? Decision);

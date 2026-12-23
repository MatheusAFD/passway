using Passway.Data.Entities;

namespace Passway.Api.Radar;

internal sealed record FoundContest(
    string Name,
    string Organization,
    ContestRegion Region,
    ContestStatus Status,
    string? Board,
    DateOnly? RegistrationEndsOn,
    int? Vacancies,
    string? Salary,
    string SourceUrl);

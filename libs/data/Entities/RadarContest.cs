namespace Passway.Data.Entities;

public sealed class RadarContest
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required ContestRegion SearchedRegion { get; init; }

    public required ContestArea SearchedArea { get; init; }

    public required string Name { get; set; }

    public required string Organization { get; set; }

    public required ContestRegion Region { get; set; }

    public required ContestStatus Status { get; set; }

    public string? Board { get; set; }

    public DateOnly? RegistrationEndsOn { get; set; }

    public int? Vacancies { get; set; }

    public string? Salary { get; set; }

    public required string SourceUrl { get; set; }

    public ContestDecision? Decision { get; set; }
}

namespace Passway.Data.Entities;

public sealed class RadarSearch
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required ContestRegion Region { get; init; }

    public required ContestArea Area { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public DateTimeOffset? CompletedAt { get; set; }
}

namespace Passway.Data.Entities;

public sealed class Subject : IOwned
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid? OwnerId { get; init; }

    public required string Slug { get; init; }

    public required string Name { get; set; }
}

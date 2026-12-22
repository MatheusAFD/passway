namespace Passway.Data.Entities;

public sealed class Subject
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Slug { get; init; }

    public required string Name { get; set; }
}

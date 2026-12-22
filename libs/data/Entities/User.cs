namespace Passway.Data.Entities;

public sealed class User
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Email { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}

namespace Passway.Data.Entities;

public sealed class User
{
    public const int EmailMaxLength = 254;

    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Email { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public AiProvider? AiProvider { get; set; }
}

namespace Passway.Data.Entities;

public sealed class Exam
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Slug { get; init; }

    public required string Board { get; set; }

    public required string Organization { get; set; }

    public required string Position { get; set; }

    public required int Year { get; set; }

    public required string SourceUrl { get; set; }

    public ICollection<Passage> Passages { get; init; } = [];

    public ICollection<Question> Questions { get; init; } = [];
}

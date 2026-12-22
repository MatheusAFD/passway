namespace Rumo.Data.Entities;

public sealed class Edital
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Slug { get; init; }

    public required string Name { get; set; }

    public required string Organization { get; set; }

    public required string Board { get; set; }

    public required int Year { get; set; }

    public DateOnly? ExamDate { get; set; }

    public ICollection<EditalSubject> Subjects { get; init; } = [];
}

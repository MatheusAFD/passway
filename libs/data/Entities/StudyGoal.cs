namespace Rumo.Data.Entities;

public sealed class StudyGoal
{
    public Guid UserId { get; init; }

    public required User User { get; init; }

    public Guid EditalId { get; set; }

    public required Edital Edital { get; set; }

    public DateOnly? ExamDate { get; set; }

    public required DateTimeOffset UpdatedAt { get; set; }
}

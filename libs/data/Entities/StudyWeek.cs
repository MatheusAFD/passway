namespace Passway.Data.Entities;

public sealed class StudyWeek
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required DateOnly StartsOn { get; init; }

    public required Guid ExamNoticeId { get; set; }

    public required DateOnly ExamDate { get; set; }

    /// <summary>Null when the routine changed and the week has to be planned again.</summary>
    public DateTimeOffset? PlannedAt { get; set; }

    public ICollection<StudySession> Sessions { get; init; } = [];
}

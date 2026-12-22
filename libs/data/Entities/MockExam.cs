namespace Passway.Data.Entities;

public sealed class MockExam
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid UserId { get; init; }

    public required Guid ExamNoticeId { get; init; }

    public ExamNotice ExamNotice { get; init; } = null!;

    public required MockExamKind Kind { get; init; }

    public required DateTimeOffset StartedAt { get; init; }

    public required DateTimeOffset EndsAt { get; init; }

    /// <summary>Null while the mock exam is open, even after its time is over.</summary>
    public DateTimeOffset? SubmittedAt { get; set; }

    public required decimal WrongAnswerPenalty { get; init; }

    public ICollection<MockExamQuestion> Questions { get; init; } = [];
}

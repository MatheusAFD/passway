namespace Passway.Data.Entities;

public sealed class ExamNoticeSubject
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid ExamNoticeId { get; init; }

    public Guid SubjectId { get; init; }

    public required Subject Subject { get; init; }

    public required string Name { get; init; }

    public required int Position { get; init; }

    public required decimal Weight { get; init; }

    public required int QuestionCount { get; init; }

    public bool IsQuestionCountEstimated { get; init; }

    public ICollection<ExamNoticeItem> Items { get; init; } = [];
}

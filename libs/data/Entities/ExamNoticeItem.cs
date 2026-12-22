namespace Passway.Data.Entities;

public sealed class ExamNoticeItem
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid ExamNoticeSubjectId { get; init; }

    public required int Position { get; init; }

    public required string Text { get; init; }

    public ICollection<Topic> Topics { get; init; } = [];
}

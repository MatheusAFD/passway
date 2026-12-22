namespace Passway.Data.Entities;

public sealed class QuestionOption
{
    public Guid QuestionId { get; init; }

    public required string Letter { get; init; }

    public required string Text { get; set; }
}

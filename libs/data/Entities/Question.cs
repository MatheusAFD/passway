using Passway.Domain.Exams;

namespace Passway.Data.Entities;

public sealed class Question
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public Guid ExamId { get; init; }

    public Exam Exam { get; init; } = null!;

    public required int Number { get; init; }

    public required QuestionType Type { get; set; }

    public string? Command { get; set; }

    public required string Statement { get; set; }

    public string? CorrectChoice { get; set; }

    public bool IsVoided { get; set; }

    public string? UnusableReason { get; set; }

    public Guid? PassageId { get; set; }

    public Passage? Passage { get; set; }

    public Guid TopicId { get; set; }

    public required Topic Topic { get; set; }

    public ICollection<QuestionOption> Options { get; init; } = [];

    public ICollection<Answer> Answers { get; init; } = [];
}

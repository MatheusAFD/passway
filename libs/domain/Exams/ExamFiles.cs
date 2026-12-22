namespace Passway.Domain.Exams;

public sealed record PassageFile(string Key, string Text);

public sealed record QuestionOptionFile(string Letter, string Text);

public sealed record QuestionFile(
    int Number,
    QuestionType Type,
    string? Command,
    string Statement,
    IReadOnlyList<QuestionOptionFile> Options,
    string? Answer,
    bool IsVoided,
    string? Passage,
    string Topic,
    string? UnusableReason);

public sealed record ExamFile(
    string Slug,
    string Board,
    string Organization,
    string Position,
    int Year,
    string SourceUrl,
    IReadOnlyList<PassageFile> Passages,
    IReadOnlyList<QuestionFile> Questions);

namespace Rumo.Domain.Import;

public sealed record CatalogTopic(string Slug, string Name);

public sealed record CatalogSubject(string Slug, string Name, IReadOnlyList<CatalogTopic> Topics);

public sealed record EditalItemFile(string Text, IReadOnlyList<string> Topics);

public sealed record EditalSubjectFile(
    string Subject,
    string Name,
    decimal Weight,
    int QuestionCount,
    IReadOnlyList<EditalItemFile> Items);

public sealed record EditalFile(
    string Slug,
    string Name,
    string Organization,
    string Board,
    int Year,
    DateOnly? ExamDate,
    IReadOnlyList<EditalSubjectFile> Subjects);

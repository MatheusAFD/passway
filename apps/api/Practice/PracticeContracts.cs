using System.Text.Json.Serialization;
using Passway.Domain.Exams;

namespace Passway.Api.Practice;

[JsonConverter(typeof(JsonStringEnumConverter<PracticeMode>))]
internal enum PracticeMode
{
    New,
    Wrong,
}

internal sealed record PracticeOptionResponse(string Letter, string Text);

internal sealed record PracticeQuestionResponse(
    Guid Id,
    string Board,
    string Organization,
    string Position,
    int Year,
    int Number,
    string SourceUrl,
    string SubjectName,
    string TopicName,
    QuestionType Type,
    string? Passage,
    string? Command,
    string Statement,
    IReadOnlyList<PracticeOptionResponse> Options);

public sealed record SubmitAnswerRequest(Guid QuestionId, string Choice);

internal sealed record AnswerResultResponse(bool IsCorrect, string CorrectChoice);

internal sealed record TopicProgressResponse(
    string Slug,
    string Name,
    int Available,
    int Answered,
    int Correct,
    IReadOnlyList<string> ExamNoticeSlugs);

internal sealed record SubjectProgressResponse(
    string Slug,
    string Name,
    int Available,
    int Answered,
    int Correct,
    IReadOnlyList<TopicProgressResponse> Topics);

internal sealed record ExamNoticeProgressResponse(string Slug, string Name, int Available, int Answered, int Correct);

internal sealed record PracticeProgressResponse(
    string ExamNoticeName,
    int Available,
    int Answered,
    int Correct,
    IReadOnlyList<SubjectProgressResponse> Subjects,
    IReadOnlyList<ExamNoticeProgressResponse> ExamNotices);

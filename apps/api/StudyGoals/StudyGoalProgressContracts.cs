namespace Passway.Api.StudyGoals;

internal sealed record StudyGoalProgressResponse(
    string ExamNoticeSlug,
    string ExamNoticeName,
    decimal StudiedShare,
    IReadOnlyList<StudyGoalSubjectResponse> Subjects);

internal sealed record StudyGoalSubjectResponse(
    string Name,
    int QuestionCount,
    decimal Weight,
    decimal ExamShare,
    IReadOnlyList<StudyGoalTopicResponse> Topics);

internal sealed record StudyGoalTopicResponse(
    string Slug,
    string Name,
    bool IsStudied,
    IReadOnlyList<string> OtherExamNoticeSlugs);

internal sealed record StudyGoalImpactResponse(int NewTopics, int SharedTopics);

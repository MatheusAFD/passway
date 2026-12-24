namespace Passway.Api.ExamNoticeUploads;

public sealed class ExamNoticeUploadOptions
{
    public const string Section = "ExamNoticeUploads";

    public int AnalysesPerDay { get; init; } = 5;
}

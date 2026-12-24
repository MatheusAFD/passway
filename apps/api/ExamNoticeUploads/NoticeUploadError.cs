namespace Passway.Api.ExamNoticeUploads;

internal enum NoticeUploadError
{
    NoDraft,
    TooLarge,
    TooManyPages,
    TooSlow,
    Unreadable,
    WithoutText,
    PositionNotChosen,
    PositionNotFound,
    WithoutContent,
    TooMuchContent,
    DraftReplaced,
    IncompleteReview,
    WithoutQuestions,
    DayLimit,
    AccountNotChosen,
    AccountNotConnected,
    UsageLimit,
    AnalysisFailed,
}

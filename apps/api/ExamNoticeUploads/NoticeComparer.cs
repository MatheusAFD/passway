using System.Text;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal sealed partial class NoticeComparer(
    AppDbContext db,
    ITutorModel model,
    TimeProvider clock,
    ILogger<NoticeComparer> logger)
{
    private static readonly TimeSpan MaxDuration = TimeSpan.FromMinutes(3);

    public async Task<(NoticeComparison? Comparison, NoticeUploadError? Error)> CompareAsync(
        Guid userId,
        NoticeCut cut,
        IReadOnlyList<KnownTopic> topics,
        string rules,
        CancellationToken cancellationToken)
    {
        var provider = await db.GetAiProviderAsync(userId, cancellationToken);
        var prompt = NoticeComparisonPrompt.Create(cut, topics, rules) with { Provider = provider };
        var reply = new StringBuilder();
        using var timeLimit = new CancellationTokenSource(MaxDuration, clock);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeLimit.Token);
        try
        {
            await foreach (var modelEvent in model.ReplyAsync(prompt, stop.Token))
            {
                if (modelEvent is TutorModelText { Text: var text })
                {
                    reply.Append(text);
                }
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            var failure = (exception as TutorModelException)?.Failure;
            LogFailure(failure is null ? exception.GetType().Name : $"{failure}");
            return (null, Describe(failure));
        }

        var comparison = NoticeComparisonReader.Read(reply.ToString());
        if (comparison is null)
        {
            LogFailure("UnreadableReply");
            return (null, NoticeUploadError.AnalysisFailed);
        }

        return (comparison, null);
    }

    private static NoticeUploadError Describe(TutorFailure? failure) => failure switch
    {
        TutorFailure.AccountNotChosen => NoticeUploadError.AccountNotChosen,
        TutorFailure.AccountNotConnected => NoticeUploadError.AccountNotConnected,
        TutorFailure.UsageLimit => NoticeUploadError.UsageLimit,
        _ => NoticeUploadError.AnalysisFailed,
    };

    [LoggerMessage(LogLevel.Warning, "The comparison of an exam notice failed: {Failure}.")]
    private partial void LogFailure(string failure);
}

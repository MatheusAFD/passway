using System.Text;
using Passway.Api.AiAccounts;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Data.Entities;

namespace Passway.Api.Radar;

internal sealed partial class ContestSearcher(
    AppDbContext db,
    ITutorModel model,
    TimeProvider clock,
    ILogger<ContestSearcher> logger)
{
    private static readonly TimeSpan MaxDuration = TimeSpan.FromMinutes(3);

    public async Task<(IReadOnlyList<FoundContest>? Contests, RadarError? Error)> SearchAsync(
        Guid userId,
        ContestRegion region,
        ContestArea area,
        CancellationToken cancellationToken)
    {
        var provider = await db.GetAiProviderAsync(userId, cancellationToken);
        var today = clock.GetSaoPauloToday();
        var prompt = ContestSearchPrompt.Create(region, area, today) with { Provider = provider };
        var reply = new StringBuilder();
        var pages = new List<string>();
        using var timeLimit = new CancellationTokenSource(MaxDuration, clock);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeLimit.Token);
        try
        {
            await foreach (var modelEvent in model.ReplyAsync(prompt, stop.Token))
            {
                switch (modelEvent)
                {
                    case TutorModelText { Text: var text }:
                        reply.Append(text);
                        break;
                    case TutorModelPages { Urls: var urls }:
                        pages.AddRange(urls);
                        break;
                }
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            var failure = (exception as TutorModelException)?.Failure;
            LogFailure(failure is null ? exception.GetType().Name : $"{failure}");
            return (null, Describe(failure));
        }

        var contests = FoundContestReader.Read(reply.ToString(), pages, region, today);
        if (contests is null)
        {
            LogFailure("UnreadableReply");
            return (null, RadarError.SearchFailed);
        }

        return (contests, null);
    }

    private static RadarError Describe(TutorFailure? failure) => failure switch
    {
        TutorFailure.AccountNotChosen => RadarError.AccountNotChosen,
        TutorFailure.AccountNotConnected => RadarError.AccountNotConnected,
        TutorFailure.UsageLimit => RadarError.UsageLimit,
        TutorFailure.WebSearchUnavailable => RadarError.SearchUnavailable,
        _ => RadarError.SearchFailed,
    };

    [LoggerMessage(LogLevel.Warning, "The contest search failed: {Failure}.")]
    private partial void LogFailure(string failure);
}

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Passway.Api.StudyGoals;
using Passway.Api.Tutor;
using Passway.Data;
using Passway.Domain.StudyPlans;
using static Passway.Api.Assistant.ToolAnswer;

namespace Passway.Api.Assistant;

internal sealed class AssistantProposalTools(AppDbContext db, TimeProvider clock)
{
    public const string DayOffTool = "propose_day_off";

    public const string DateParameter = "date";

    public const string DateFormat = "yyyy-MM-dd";

    private const string StudySessionTool = "propose_study_session";

    private const string TopicParameter = "topic";

    private const string MinutesParameter = "minutes";

    private const string Prepared =
        "Proposta pronta. Nada mudou ainda: a pessoa vê a proposta abaixo da resposta e decide se confirma.";

    private static readonly int[] AllowedMinutes =
        [ExtraSessionRules.ShortMinutes, ExtraSessionRules.SuggestedMinutes, ExtraSessionRules.LongMinutes];

    private static readonly string DescribedMinutes =
        $"{AllowedMinutes[0]}, {AllowedMinutes[1]} ou {AllowedMinutes[2]}";

    public IReadOnlyList<TutorTool> CreateFor(IReadOnlyList<StudiedNotice> notices, TutorProposals proposals) =>
    [
        new(
            DayOffTool,
            "Prepara um dia de folga, que a pessoa confirma na tela. Não muda nada. Use quando ela disser que não "
                + "pode ou não quer estudar em um dia. Para saber a data, consulte antes get_study_week, que diz que "
                + "dia é hoje.",
            Source: null,
            [new(DateParameter, "string", "Obrigatório. O dia da folga, de hoje em diante, como AAAA-MM-DD.")],
            (input, _) => Task.FromResult(ProposeDayOff(input, proposals))),
        new(
            StudySessionTool,
            "Prepara uma sessão de estudo para agora, que a pessoa confirma na tela. Não muda nada. Use quando ela "
                + "quiser estudar um assunto fora da rotina.",
            Source: null,
            [
                new(TopicParameter, "string", "Obrigatório. Um só assunto dos editais dela, como \"crase\"."),
                new(
                    MinutesParameter,
                    "integer",
                    $"Obrigatório. {DescribedMinutes}. Se a pessoa não disser, use "
                        + $"{ExtraSessionRules.SuggestedMinutes}."),
            ],
            (input, cancellationToken) => ProposeStudySessionAsync(notices, input, proposals, cancellationToken)),
    ];

    private string ProposeDayOff(TutorToolInput input, TutorProposals proposals)
    {
        var today = clock.GetSaoPauloToday();
        if (!DateOnly.TryParseExact(
            input.GetString(DateParameter),
            DateFormat,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var date))
        {
            return Serialize(new { message = "Informe em date um dia que existe, como AAAA-MM-DD.", today });
        }

        if (date < today)
        {
            return Serialize(new { message = "Esse dia já passou. A folga vale de hoje em diante.", today });
        }

        proposals.Add(new TutorProposal(TutorProposalKind.DayOff, Date: date));
        return Serialize(new { message = Prepared, date, date.DayOfWeek });
    }

    private async Task<string> ProposeStudySessionAsync(
        IReadOnlyList<StudiedNotice> notices,
        TutorToolInput input,
        TutorProposals proposals,
        CancellationToken cancellationToken)
    {
        if (input.GetInt32(MinutesParameter) is not { } minutes || !AllowedMinutes.Contains(minutes))
        {
            return Explain($"Informe em minutes a duração da sessão: {DescribedMinutes}.");
        }

        if (input.GetString(TopicParameter) is not { } wanted)
        {
            return Explain("Informe em topic o assunto da sessão.");
        }

        var topics = await GetTopicsAsync(notices, cancellationToken);
        var found = FindTopics(topics, wanted);
        if (found.Count == 0)
        {
            return Serialize(new
            {
                message = "Esse assunto não está nos editais da pessoa.",
                subjects = topics.Select(topic => topic.SubjectName).Distinct(),
            });
        }

        if (found.Count > 1)
        {
            return Serialize(new
            {
                message = "Isso vale para mais de um assunto. Escolha só um.",
                topics = found.Select(topic => topic.Name),
            });
        }

        var chosen = found[0];
        proposals.Add(new TutorProposal(
            TutorProposalKind.StudySession,
            TopicSlug: chosen.Slug,
            TopicName: chosen.Name,
            Minutes: minutes));
        return Serialize(new { message = Prepared, topic = chosen.Name, chosen.SubjectName, minutes });
    }

    private static List<StudyTopic> FindTopics(List<StudyTopic> topics, string wanted)
    {
        var exact = topics.FindAll(topic => topic.Name.IsSameAs(wanted));
        return exact.Count > 0
            ? exact
            : topics.FindAll(topic => topic.Name.IsAbout(wanted) || topic.SubjectName.IsAbout(wanted));
    }

    private Task<List<StudyTopic>> GetTopicsAsync(
        IReadOnlyList<StudiedNotice> notices,
        CancellationToken cancellationToken)
    {
        var noticeIds = notices.GetIds();
        return db.ExamNotices
            .Where(notice => noticeIds.Contains(notice.Id))
            .SelectMany(notice => notice.Subjects)
            .SelectMany(subject => subject.Items)
            .SelectMany(item => item.Topics)
            .Select(topic => new { topic.Slug, topic.Name, SubjectName = topic.Subject.Name })
            .Distinct()
            .OrderBy(topic => topic.SubjectName)
            .ThenBy(topic => topic.Name)
            .Select(topic => new StudyTopic(topic.Slug, topic.Name, topic.SubjectName))
            .ToListAsync(cancellationToken);
    }

    private sealed record StudyTopic(string Slug, string Name, string SubjectName);
}

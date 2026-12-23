using Microsoft.Extensions.Options;
using Passway.Api.Radar;
using Passway.Api.Tutor;
using Passway.Data.Entities;
using static Passway.Api.Assistant.ToolAnswer;

namespace Passway.Api.Assistant;

internal sealed class AssistantRadarTools(
    IServiceScopeFactory scopes,
    IOptions<RadarOptions> options,
    TimeProvider clock)
{
    public const string FindContestsTool = "find_contests";

    private const string RegionParameter = "region";

    private const string AreaParameter = "area";

    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(24);

    private static readonly string DescribedAreas = string.Join(", ", Enum.GetNames<ContestArea>());

    public IReadOnlyList<TutorTool> CreateFor(Guid userId) =>
    [
        new(
            FindContestsTool,
            "Concursos públicos com inscrições abertas ou previstas, do Radar da pessoa, com prazo, banca, vagas, "
                + "salário e a página de onde veio cada um. Se o Radar não tiver nada das últimas 24 horas, faz uma "
                + "busca na internet, que leva até um minuto. Use só quando ela perguntar por concursos, uma vez por "
                + "resposta.",
            TutorSource.Radar,
            [
                new(RegionParameter, "string", "Sigla do estado, como CE, ou BR para o país todo, que é o padrão."),
                new(AreaParameter, "string", $"Uma destas: {DescribedAreas}. O padrão é {ContestArea.Any}."),
            ],
            (input, cancellationToken) => FindContestsAsync(userId, input, cancellationToken)),
    ];

    private async Task<string> FindContestsAsync(
        Guid userId,
        TutorToolInput input,
        CancellationToken cancellationToken)
    {
        if (Read(input, RegionParameter, ContestRegion.BR) is not { } region)
        {
            return Explain("Esse local não existe. Use a sigla de um estado ou BR.");
        }

        if (Read(input, AreaParameter, ContestArea.Any) is not { } area)
        {
            return Explain($"Essa área não existe. Use uma destas: {DescribedAreas}.");
        }

        await using var scope = scopes.CreateAsyncScope();
        var radar = scope.ServiceProvider.GetRequiredService<RadarService>();
        var saved = await radar.GetAsync(userId, region, area, cancellationToken);
        if (saved.SearchedAt > clock.GetUtcNow() - MaxAge)
        {
            return Describe(saved);
        }

        var (response, error) = await radar.SearchAsync(userId, region, area, cancellationToken);
        return error is { } reason
            ? Explain(RadarProblems.GetDetail(reason, options.Value))
            : Describe(response!);
    }

    private static TEnum? Read<TEnum>(TutorToolInput input, string name, TEnum fallback)
        where TEnum : struct, Enum =>
        input.GetString(name) is { } text ? ContestNames.Read<TEnum>(text) : fallback;

    private static string Describe(RadarResponse radar)
    {
        var contests = radar.Contests
            .Where(contest => contest.Decision != ContestDecision.Dismissed)
            .Select(contest => new
            {
                contest.Name,
                contest.Organization,
                contest.Region,
                contest.Status,
                contest.Board,
                contest.RegistrationEndsOn,
                contest.IsRegistrationOver,
                contest.Vacancies,
                contest.Salary,
                contest.SourceUrl,
                contest.IsSourceOfficial,
                IsInterested = contest.Decision == ContestDecision.Interested,
            })
            .ToList();
        return contests.Count == 0
            ? Explain("A busca não encontrou nenhum concurso com fonte para esse local e essa área.")
            : Serialize(new { radar.Region, radar.Area, SearchedAt = radar.SearchedAt?.ToSaoPaulo(), contests });
    }
}

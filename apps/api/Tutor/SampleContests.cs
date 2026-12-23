using System.Text.Json;

namespace Passway.Api.Tutor;

internal static class SampleContests
{
    private const string CourtPage = "https://concurso.exemplo.jus.br/edital";

    private const string CityPage = "https://noticias.example.com/concurso-prefeitura";

    private const string UniversityPage = "https://noticias.example.com/concurso-universidade";

    public static IReadOnlyList<string> Pages { get; } = [CourtPage, CityPage, UniversityPage];

    public static string CreateReply(DateOnly today) => JsonSerializer.Serialize(new
    {
        contests = new object[]
        {
            new
            {
                name = "Exemplo: Técnico Judiciário",
                organization = "Tribunal de exemplo",
                region = "BR",
                status = "Open",
                board = "Banca de exemplo",
                registrationEndsOn = $"{today.AddDays(20):yyyy-MM-dd}",
                vacancies = 40,
                salary = "R$ 5.200",
                sourceUrl = CourtPage,
            },
            new
            {
                name = "Exemplo: Assistente Administrativo",
                organization = "Prefeitura de exemplo",
                region = "BR",
                status = "Open",
                board = (string?)null,
                registrationEndsOn = $"{today.AddDays(5):yyyy-MM-dd}",
                vacancies = 12,
                salary = (string?)null,
                sourceUrl = CityPage,
            },
            new
            {
                name = "Exemplo: Analista",
                organization = "Universidade de exemplo",
                region = "BR",
                status = "Expected",
                board = (string?)null,
                registrationEndsOn = (string?)null,
                vacancies = (int?)null,
                salary = (string?)null,
                sourceUrl = UniversityPage,
            },
        },
    });
}

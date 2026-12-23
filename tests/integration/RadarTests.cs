using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Passway.Api.Tutor;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class RadarTests(TestContext testContext)
{
    private const string Email = "ana@example.com";

    private const string Url = "/api/radar";

    private const string SearchesUrl = $"{Url}/searches";

    private const string Organization = "Tribunal Exemplo";

    private static readonly DateOnly Today = AssistantScenario.Monday;

    private ApiFactory _api = null!;
    private HttpClient _client = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        AssistantScenario.MoveTo(_api, Today, 8);
        _client = await _api.CreateSignedInClientAsync(Email, Token);
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Get_BeforeAnySearch_IsEmpty()
    {
        var radar = await GetAsync();

        Assert.IsNull(radar.Region);
        Assert.IsNull(radar.Area);
        Assert.IsNull(radar.SearchedAt);
        Assert.IsEmpty(radar.Contests);
    }

    [TestMethod]
    public async Task Get_WithoutFilter_ReturnsTheLatestSearch()
    {
        Find(CreateContest("Técnico"));
        await SearchAsync("SP", "Courts");
        _api.Clock.Now += TimeSpan.FromMinutes(5);
        Find(CreateContest("Agente", region: "RJ"));
        await SearchAsync("RJ", "Police");

        var radar = await GetAsync();

        Assert.AreEqual("RJ", radar.Region);
        Assert.AreEqual("Police", radar.Area);
        Assert.AreEqual(_api.Clock.Now, radar.SearchedAt);
        AssertNames(["Agente"], radar);
    }

    [TestMethod]
    public async Task Get_WithoutFilter_IgnoresASearchThatFailed()
    {
        Find(CreateContest("Técnico"));
        await SearchAsync("SP", "Courts");
        _api.Clock.Now += TimeSpan.FromMinutes(5);
        _api.Tutor.Failure = new HttpRequestException();
        await PostAsync("RJ", "Police");

        var radar = await GetAsync();

        Assert.AreEqual("SP", radar.Region);
        AssertNames(["Técnico"], radar);
    }

    [TestMethod]
    public async Task Get_WithAFilter_ReturnsItPlusEveryInterestedContest()
    {
        Find(CreateContest("Técnico"), CreateContest("Analista"), CreateContest("Oficial"));
        var courts = await SearchAsync("SP", "Courts");
        await DecideAsync(courts, "Analista", "Interested");
        await DecideAsync(courts, "Oficial", "Dismissed");
        Find(CreateContest("Agente", Today.AddDays(20), region: "RJ"));
        await SearchAsync("RJ", "Police");
        Find(CreateContest("Perito", Today.AddDays(30), region: "RJ"));
        await SearchAsync("RJ", "Technology");

        var radar = await GetAsync("?region=RJ&area=Police");

        Assert.AreEqual("RJ", radar.Region);
        Assert.AreEqual("Police", radar.Area);
        AssertSameNames(["Agente", "Analista"], radar);
    }

    [TestMethod]
    public async Task Get_FilterNeverSearched_HasNoSearchTime()
    {
        Find(CreateContest("Técnico"));
        await SearchAsync("SP", "Courts");

        var radar = await GetAsync("?region=RJ&area=Police");

        Assert.AreEqual("RJ", radar.Region);
        Assert.AreEqual("Police", radar.Area);
        Assert.IsNull(radar.SearchedAt);
        Assert.IsEmpty(radar.Contests);
    }

    [TestMethod]
    public async Task Search_SavesAndReturnsTheNearestDeadlineFirst()
    {
        Find(
            CreateContest("Sem data", deadline: null),
            CreateContest("Mais longe", deadline: Today.AddDays(30)),
            CreateContest("Mais perto", deadline: Today.AddDays(3)));

        var radar = await SearchAsync();

        Assert.AreEqual("SP", radar.Region);
        Assert.AreEqual("Courts", radar.Area);
        Assert.AreEqual(_api.Clock.Now, radar.SearchedAt);
        AssertNames(["Mais perto", "Mais longe", "Sem data"], radar);
        CollectionAssert.AreEqual(radar.Contests, (await GetAsync()).Contests);
    }

    [TestMethod]
    public async Task Search_ReturnsEveryDetailOfTheContest()
    {
        var found = CreateContest("Técnico", url: "https://www.exemplo.jus.br/edital");
        found["status"] = "Announced";
        found["board"] = "Banca Exemplo";
        found["vacancies"] = 12;
        found["salary"] = "R$ 5.000,00";
        Find(found);

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.AreEqual(
            new Contest(
                contest.Id,
                "Técnico",
                Organization,
                "SP",
                "Announced",
                "Banca Exemplo",
                Today.AddDays(10),
                IsRegistrationOver: false,
                12,
                "R$ 5.000,00",
                "https://www.exemplo.jus.br/edital",
                IsSourceOfficial: true,
                Decision: null),
            contest);
    }

    [TestMethod]
    public async Task Search_PageOfAnotherSite_IsNotOfficial()
    {
        Find(CreateContest("Técnico", url: "https://gov.br.example.com/edital"));

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.IsFalse(contest.IsSourceOfficial);
    }

    [TestMethod]
    public async Task Search_NothingFound_IsAnEmptyRadarWithASearchTime()
    {
        var radar = await SearchAsync();

        Assert.IsEmpty(radar.Contests);
        Assert.IsNotNull(radar.SearchedAt);
    }

    [TestMethod]
    public async Task Search_PromptOnlySearchesTheWebAndHoldsNothingAboutThePerson()
    {
        await SampleData.LoadAsync(_api, Token);
        await new AssistantScenario(_api, _client, Token).ChooseAsync("court");

        await SearchAsync("SP", "Courts");

        var prompt = Assert.ContainsSingle(_api.Tutor.Prompts);
        Assert.IsTrue(prompt.CanSearchWeb);
        Assert.IsEmpty(prompt.Tools);
        Assert.IsEmpty(prompt.History);
        Assert.IsNull(prompt.QuestionContext);
        Assert.AreEqual(
            "Hoje é 2027-03-01. Local: estado de sigla SP, além de concursos nacionais. "
                + "Área: tribunais e Ministério Público.",
            prompt.Message);
        Assert.DoesNotContain(Email, prompt.Instructions);
        Assert.DoesNotContain(SampleData.Court.Name, prompt.Instructions);
    }

    [TestMethod]
    public async Task Search_InstructionsAreTheSameForEveryone()
    {
        await SearchAsync("SP", "Courts");
        await SearchAsync("BR", "Any", await _api.CreateSignedInClientAsync("bia@example.com", Token));

        Assert.HasCount(2, _api.Tutor.Prompts);
        Assert.ContainsSingle(_api.Tutor.Prompts.Select(prompt => prompt.Instructions).Distinct());
    }

    [TestMethod]
    public async Task Search_LinkTheSearchDidNotReturn_IsDropped()
    {
        Find(CreateContest("Técnico"), CreateContest("Inventado", url: "https://example.com/inventado"));
        _api.Tutor.FoundPages = ["https://example.com/tecnico"];

        AssertNames(["Técnico"], await SearchAsync());
    }

    [TestMethod]
    [DataRow("ftp://example.com/edital")]
    [DataRow("javascript:alert(1)")]
    [DataRow("file:///etc/hosts")]
    [DataRow("example.com/edital")]
    [DataRow("https://ana@example.com/edital")]
    [DataRow("")]
    public async Task Search_LinkThatIsNotAPlainWebPage_IsDropped(string url)
    {
        Find(CreateContest("Técnico", url: url));

        Assert.IsEmpty((await SearchAsync()).Contests);
    }

    [TestMethod]
    [DataRow("name", null)]
    [DataRow("name", " \n ")]
    [DataRow("organization", null)]
    [DataRow("organization", "")]
    [DataRow("status", null)]
    [DataRow("status", "Closed")]
    [DataRow("status", "1")]
    [DataRow("status", "Open, Announced")]
    [DataRow("sourceUrl", null)]
    public async Task Search_ContestWithoutWhatIdentifiesIt_IsDropped(string field, string? value)
    {
        var incomplete = CreateContest("Incompleto");
        incomplete[field] = value;
        Find(incomplete, CreateContest("Técnico"));

        AssertNames(["Técnico"], await SearchAsync());
    }

    [TestMethod]
    [DataRow("name")]
    [DataRow("organization")]
    [DataRow("status")]
    [DataRow("sourceUrl")]
    public async Task Search_ContestMissingARequiredField_IsDropped(string field)
    {
        var incomplete = CreateContest("Incompleto");
        incomplete.Remove(field);
        Find(incomplete, CreateContest("Técnico"));

        AssertNames(["Técnico"], await SearchAsync());
    }

    [TestMethod]
    public async Task Search_DeadlineAlreadyPast_IsDroppedButTodayIsKept()
    {
        Find(
            CreateContest("Ontem", deadline: Today.AddDays(-1)),
            CreateContest("Hoje", deadline: Today));

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.AreEqual("Hoje", contest.Name);
        Assert.IsFalse(contest.IsRegistrationOver);
    }

    [TestMethod]
    public async Task Search_LateAtNight_TodayIsTheDayInSaoPaulo()
    {
        AssistantScenario.MoveTo(_api, Today, 23);
        Find(CreateContest("Hoje", deadline: Today));

        AssertNames(["Hoje"], await SearchAsync());
    }

    [TestMethod]
    public async Task Search_State_KeepsItsContestsAndTheNationalOnes()
    {
        Find(
            CreateContest("Estadual", region: "SP"),
            CreateContest("Nacional", region: "BR"),
            CreateContest("Vizinho", region: "RJ"));

        AssertSameNames(["Estadual", "Nacional"], await SearchAsync("SP"));
    }

    [TestMethod]
    public async Task Search_WholeCountry_KeepsEveryState()
    {
        Find(CreateContest("Paulista", region: "SP"), CreateContest("Fluminense", region: "RJ"));

        AssertSameNames(["Paulista", "Fluminense"], await SearchAsync("BR"));
    }

    [TestMethod]
    [DataRow("SP, RJ")]
    [DataRow("19")]
    public async Task Search_RegionOutsideTheList_NeverBecomesAnotherState(string region)
    {
        Find(CreateContest("Técnico", region: region));

        var contest = Assert.ContainsSingle((await SearchAsync("BR")).Contests);

        Assert.AreEqual("BR", contest.Region);
    }

    [TestMethod]
    [DataRow("https://example.com/edital/")]
    [DataRow("https://example.com/edital#inscricoes")]
    [DataRow("https://example.com/edital/#inscricoes")]
    [DataRow("https://EXAMPLE.com/edital")]
    public async Task Search_LinkWithTheSameAddress_IsKept(string url)
    {
        Find(CreateContest("Técnico", url: url));
        _api.Tutor.FoundPages = ["https://example.com/edital"];

        AssertNames(["Técnico"], await SearchAsync());
    }

    [TestMethod]
    [DataRow("https://example.com/edital?id=2")]
    [DataRow("https://example.com/edital/2")]
    [DataRow("https://example.com.br/edital")]
    [DataRow("https://example.com/")]
    public async Task Search_LinkWithAnotherAddress_IsDropped(string url)
    {
        Find(CreateContest("Técnico", url: url));
        _api.Tutor.FoundPages = ["https://example.com/edital?id=1", "https://example.com/edital"];

        Assert.IsEmpty((await SearchAsync()).Contests);
    }

    [TestMethod]
    public async Task Search_SameContestTwiceInTheReply_IsKeptOnce()
    {
        Find(CreateContest("Técnico"), CreateContest("TECNICO", url: "https://example.com/outra"));

        AssertNames(["Técnico"], await SearchAsync());
    }

    [TestMethod]
    public async Task Search_DetailsNotFound_StayEmpty()
    {
        Find(CreateContest("Técnico", deadline: null));

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.IsNull(contest.Board);
        Assert.IsNull(contest.RegistrationEndsOn);
        Assert.IsNull(contest.Vacancies);
        Assert.IsNull(contest.Salary);
        Assert.IsFalse(contest.IsRegistrationOver);
    }

    [TestMethod]
    [DataRow("\"31/03/2027\"")]
    [DataRow("\"2027-02-30\"")]
    [DataRow("\"em breve\"")]
    [DataRow("20270331")]
    public async Task Search_InvalidDeadline_StaysEmpty(string deadline)
    {
        var found = CreateContest("Técnico");
        found["registrationEndsOn"] = JsonNode.Parse(deadline);
        Find(found);

        Assert.IsNull(Assert.ContainsSingle((await SearchAsync()).Contests).RegistrationEndsOn);
    }

    [TestMethod]
    [DataRow("\"12\"")]
    [DataRow("\"cadastro reserva\"")]
    [DataRow("12.5")]
    [DataRow("0")]
    [DataRow("-3")]
    [DataRow("99999999999")]
    public async Task Search_InvalidVacancies_StayEmpty(string vacancies)
    {
        var found = CreateContest("Técnico");
        found["vacancies"] = JsonNode.Parse(vacancies);
        Find(found);

        Assert.IsNull(Assert.ContainsSingle((await SearchAsync()).Contests).Vacancies);
    }

    [TestMethod]
    public async Task Search_LongText_IsCut()
    {
        var found = CreateContest(new string('n', 161));
        found["organization"] = new string('o', 160);
        found["board"] = new string('b', 81);
        found["salary"] = new string('s', 5000);
        Find(found);

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.AreEqual($"{new string('n', 159)}…", contest.Name);
        Assert.AreEqual(new string('o', 160), contest.Organization);
        Assert.AreEqual($"{new string('b', 79)}…", contest.Board);
        Assert.AreEqual($"{new string('s', 79)}…", contest.Salary);
    }

    [TestMethod]
    public async Task Search_ControlCharacters_AreRemoved()
    {
        var found = CreateContest("\u0000Técnico\r\n\tdo\u202E \u200BTribunal\u0007");
        found["salary"] = "\u0000";
        Find(found);

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.AreEqual("Técnico do Tribunal", contest.Name);
        Assert.IsNull(contest.Salary);
    }

    [TestMethod]
    public async Task Search_BrokenCharacterInAContest_DropsOnlyThatContest()
    {
        Find(CreateContest("Quebrado"), CreateContest("Técnico"));
        _api.Tutor.SearchReply = _api.Tutor.SearchReply.Replace(
            "\"Quebrado\"",
            """
            "\ud800"
            """,
            StringComparison.Ordinal);

        AssertNames(["Técnico"], await SearchAsync());
    }

    [TestMethod]
    public async Task Search_TextAroundTheJson_IsAccepted()
    {
        Find(CreateContest("Técnico"));
        _api.Tutor.SearchReply = $"Encontrei isto:\n```json\n{_api.Tutor.SearchReply}\n```\nBoa sorte!";

        AssertNames(["Técnico"], await SearchAsync());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("Não encontrei nada.")]
    [DataRow("{broken}")]
    [DataRow("} {")]
    [DataRow("{}")]
    [DataRow("""{"contests":null}""")]
    [DataRow("""{"contests":{"name":"Técnico"}}""")]
    public async Task Search_ReplyWithoutTheContests_Returns502AndKeepsWhatWasSaved(string reply)
    {
        Find(CreateContest("Técnico"));
        var before = await SearchAsync();
        _api.Clock.Now += TimeSpan.FromMinutes(5);
        _api.Tutor.SearchReply = reply;

        var response = await PostAsync();

        await AssertProblemAsync(HttpStatusCode.BadGateway, "A busca parou no meio. Tente de novo.", response);
        var after = await GetAsync();
        Assert.AreEqual(before.SearchedAt, after.SearchedAt);
        CollectionAssert.AreEqual(before.Contests, after.Contests);
    }

    [TestMethod]
    public async Task Search_Again_ReplacesTheUndecidedContests()
    {
        Find(CreateContest("Antigo"));
        await SearchAsync();
        Find(CreateContest("Novo"));

        AssertNames(["Novo"], await SearchAsync());
        AssertNames(["Novo"], await GetAsync());
    }

    [TestMethod]
    public async Task Search_AnotherFilter_KeepsTheUndecidedContestsOfTheFirst()
    {
        Find(CreateContest("Técnico"));
        await SearchAsync("SP", "Courts");
        Find(CreateContest("Agente"));
        await SearchAsync("SP", "Police");

        AssertNames(["Técnico"], await GetAsync("?region=SP&area=Courts"));
    }

    [TestMethod]
    [DataRow("Interested")]
    [DataRow("Dismissed")]
    public async Task Search_Again_KeepsADecidedContestThatWasNotFound(string decision)
    {
        Find(CreateContest("Técnico"));
        await DecideAsync(await SearchAsync(), "Técnico", decision);
        Find();

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.AreEqual("Técnico", contest.Name);
        Assert.AreEqual(decision, contest.Decision);
    }

    [TestMethod]
    [DataRow("Interested")]
    [DataRow("Dismissed")]
    public async Task Search_Again_RecognisesADecidedContestByItsNameAndUpdatesIt(string decision)
    {
        Find(CreateContest("Técnico Judiciário"));
        var before = await SearchAsync();
        await DecideAsync(before, "Técnico Judiciário", decision);
        var found = CreateContest("TECNICO JUDICIARIO", deadline: Today.AddDays(40), url: "https://example.com/novo");
        found["organization"] = "tribunal exemplo";
        found["status"] = "Announced";
        found["board"] = "Banca Exemplo";
        found["vacancies"] = 30;
        found["salary"] = "R$ 7.000,00";
        Find(found);

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.AreEqual(before.Contests[0].Id, contest.Id);
        Assert.AreEqual(decision, contest.Decision);
        Assert.AreEqual("Announced", contest.Status);
        Assert.AreEqual("Banca Exemplo", contest.Board);
        Assert.AreEqual(Today.AddDays(40), contest.RegistrationEndsOn);
        Assert.AreEqual(30, contest.Vacancies);
        Assert.AreEqual("R$ 7.000,00", contest.Salary);
        Assert.AreEqual("https://example.com/novo", contest.SourceUrl);
    }

    [TestMethod]
    [DataRow("Interested")]
    [DataRow("Dismissed")]
    public async Task Search_Again_RecognisesADecidedContestByItsDeadline(string decision)
    {
        Find(CreateContest("Técnico"));
        var before = await SearchAsync();
        await DecideAsync(before, "Técnico", decision);
        Find(CreateContest("Concurso para técnicos e analistas"));

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.AreEqual(before.Contests[0].Id, contest.Id);
        Assert.AreEqual("Concurso para técnicos e analistas", contest.Name);
        Assert.AreEqual(decision, contest.Decision);
    }

    [TestMethod]
    public async Task Search_Again_DetailsNoLongerFoundKeepTheKnownValue()
    {
        var found = CreateContest("Técnico");
        found["board"] = "Banca Exemplo";
        found["vacancies"] = 12;
        found["salary"] = "R$ 5.000,00";
        Find(found);
        await DecideAsync(await SearchAsync(), "Técnico", "Interested");
        Find(CreateContest("Técnico", deadline: null));

        var contest = Assert.ContainsSingle((await SearchAsync()).Contests);

        Assert.AreEqual("Banca Exemplo", contest.Board);
        Assert.AreEqual(12, contest.Vacancies);
        Assert.AreEqual("R$ 5.000,00", contest.Salary);
        Assert.AreEqual(Today.AddDays(10), contest.RegistrationEndsOn);
    }

    [TestMethod]
    [DataRow("Tribunal Exemplo", 20)]
    [DataRow("Agência Exemplo", 10)]
    public async Task Search_Again_AnotherContestIsNotMistakenForADecidedOne(string organization, int daysLeft)
    {
        Find(CreateContest("Técnico"));
        await DecideAsync(await SearchAsync(), "Técnico", "Dismissed");
        var other = CreateContest("Analista", deadline: Today.AddDays(daysLeft));
        other["organization"] = organization;
        Find(other);

        var radar = await SearchAsync();

        AssertSameNames(["Técnico", "Analista"], radar);
        Assert.IsNull(radar.Contests.Single(contest => contest.Name == "Analista").Decision);
    }

    [TestMethod]
    [DataRow("Técnico", "Analista")]
    [DataRow("Analista", "Técnico")]
    public async Task Search_Again_SameOrganizationAndDeadline_TheNameDecidesWhichIsWhich(string first, string second)
    {
        Find(CreateContest("Técnico"), CreateContest("Analista"));
        await DecideAsync(await SearchAsync(), "Técnico", "Dismissed");
        Find(CreateContest(first), CreateContest(second));

        var radar = await SearchAsync();

        AssertSameNames(["Técnico", "Analista"], radar);
        Assert.AreEqual("Dismissed", radar.Contests.Single(contest => contest.Name == "Técnico").Decision);
        Assert.IsNull(radar.Contests.Single(contest => contest.Name == "Analista").Decision);
    }

    [TestMethod]
    [DataRow("Técnico", "Analista")]
    [DataRow("Analista", "Técnico")]
    public async Task Search_Again_TwoDecidedWithTheSameDeadline_KeepTheirOwnDecisions(string first, string second)
    {
        Find(CreateContest("Técnico"), CreateContest("Analista"));
        var before = await SearchAsync();
        await DecideAsync(before, "Técnico", "Dismissed");
        await DecideAsync(before, "Analista", "Interested");
        Find(CreateContest(first), CreateContest(second));

        var radar = await SearchAsync();

        Assert.HasCount(2, radar.Contests);
        Assert.AreEqual("Dismissed", radar.Contests.Single(contest => contest.Name == "Técnico").Decision);
        Assert.AreEqual("Interested", radar.Contests.Single(contest => contest.Name == "Analista").Decision);
    }

    [TestMethod]
    [DataRow("Interested", 1)]
    [DataRow("Dismissed", 0)]
    public async Task Decide_SameContestInAnotherFilter_IsNotShownTwice(string decision, int expectedCount)
    {
        Find(CreateContest("Técnico"), CreateContest("Analista"));
        await SearchAsync("BR", "Any");
        var radar = await SearchAsync("SP", "Any");

        await DecideAsync(radar, "Técnico", decision);

        var other = await GetAsync("?region=BR&area=Any");
        Assert.AreEqual(expectedCount, other.Contests.Count(contest => contest.Name == "Técnico"));
        Assert.AreEqual(1, other.Contests.Count(contest => contest.Name == "Analista"));
    }

    [TestMethod]
    public async Task Decide_KeepsTheLastDecision()
    {
        Find(CreateContest("Técnico"));
        var radar = await SearchAsync();

        await DecideAsync(radar, "Técnico", "Interested");
        Assert.AreEqual("Interested", (await GetAsync()).Contests[0].Decision);

        await DecideAsync(radar, "Técnico", "Dismissed");
        Assert.AreEqual("Dismissed", (await GetAsync()).Contests[0].Decision);
    }

    [TestMethod]
    public async Task ForgetDecision_LeavesTheContestUndecided()
    {
        Find(CreateContest("Técnico"));
        var radar = await SearchAsync();
        await DecideAsync(radar, "Técnico", "Interested");

        var response = await _client.DeleteAsync(GetDecisionUrl(radar.Contests[0].Id), Token);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.IsNull((await GetAsync()).Contests[0].Decision);
    }

    [TestMethod]
    public async Task Decision_UnknownContest_Returns404()
    {
        var url = GetDecisionUrl(Guid.NewGuid());

        await AssertProblemAsync(HttpStatusCode.NotFound, await PutDecisionAsync(_client, url, "Interested"));
        await AssertProblemAsync(HttpStatusCode.NotFound, await _client.DeleteAsync(url, Token));
    }

    [TestMethod]
    public async Task Decision_AnotherPersonsContest_Returns404AndChangesNothing()
    {
        Find(CreateContest("Técnico"));
        var radar = await SearchAsync();
        await DecideAsync(radar, "Técnico", "Interested");
        var url = GetDecisionUrl(radar.Contests[0].Id);
        var other = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        await AssertProblemAsync(HttpStatusCode.NotFound, await PutDecisionAsync(other, url, "Dismissed"));
        await AssertProblemAsync(HttpStatusCode.NotFound, await other.DeleteAsync(url, Token));

        Assert.AreEqual("Interested", (await GetAsync()).Contests[0].Decision);
    }

    [TestMethod]
    [DataRow("""{"decision":"Maybe"}""")]
    [DataRow("""{"decision":99}""")]
    [DataRow("""{"decision":null}""")]
    [DataRow("{}")]
    public async Task Decide_InvalidDecision_Returns400(string body)
    {
        Find(CreateContest("Técnico"));
        var radar = await SearchAsync();
        using var content = new StringContent(body, mediaType: new("application/json"));

        var response = await _client.PutAsync(GetDecisionUrl(radar.Contests[0].Id), content, Token);

        await AssertProblemAsync(HttpStatusCode.BadRequest, response);
        Assert.IsNull((await GetAsync()).Contests[0].Decision);
    }

    [TestMethod]
    public async Task Radar_OfAnotherPerson_IsNeverShownNorReplaced()
    {
        Find(CreateContest("Técnico"), CreateContest("Analista"));
        await DecideAsync(await SearchAsync(), "Analista", "Interested");
        var other = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        Assert.IsEmpty((await GetAsync(client: other)).Contests);
        Assert.IsEmpty((await GetAsync("?region=SP&area=Courts", other)).Contests);
        Find(CreateContest("Agente"));
        AssertNames(["Agente"], await SearchAsync(client: other));
        AssertSameNames(["Técnico", "Analista"], await GetAsync());
    }

    [TestMethod]
    public async Task Get_DeadlinePasses_OnlyTheInterestedContestStaysAsOver()
    {
        Find(
            CreateContest("Indeciso", deadline: Today),
            CreateContest("Escolhido", deadline: Today),
            CreateContest("Descartado", deadline: Today),
            CreateContest("Aberto", deadline: Today.AddDays(5)));
        var radar = await SearchAsync();
        await DecideAsync(radar, "Escolhido", "Interested");
        await DecideAsync(radar, "Descartado", "Dismissed");
        AssistantScenario.MoveTo(_api, Today.AddDays(1), 0);

        var after = await GetAsync();

        AssertNames(["Aberto", "Escolhido"], after);
        Assert.IsFalse(after.Contests[0].IsRegistrationOver);
        Assert.IsTrue(after.Contests[1].IsRegistrationOver);
    }

    [TestMethod]
    public async Task Search_OverTheDayLimit_Returns429WithoutCallingTheModel()
    {
        await SearchTenTimesAsync();

        var response = await PostAsync();

        await AssertProblemAsync(
            HttpStatusCode.TooManyRequests,
            "Você chegou ao limite de 10 buscas em 24 horas. Volte mais tarde.",
            response);
        Assert.HasCount(10, _api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Search_FailedSearches_CountTowardsTheDayLimit()
    {
        _api.Tutor.Failure = new HttpRequestException();
        for (var count = 0; count < 10; count++)
        {
            Assert.AreEqual(HttpStatusCode.BadGateway, (await PostAsync()).StatusCode);
        }

        _api.Tutor.Failure = null;

        Assert.AreEqual(HttpStatusCode.TooManyRequests, (await PostAsync()).StatusCode);
    }

    [TestMethod]
    public async Task Search_DayLimit_IsFreeAgainAfter24Hours()
    {
        await SearchTenTimesAsync();
        _api.Clock.Now += TimeSpan.FromHours(24) - TimeSpan.FromMinutes(1);
        Assert.AreEqual(HttpStatusCode.TooManyRequests, (await PostAsync()).StatusCode);

        _api.Clock.Now += TimeSpan.FromMinutes(1);

        Assert.AreEqual(HttpStatusCode.OK, (await PostAsync()).StatusCode);
    }

    [TestMethod]
    public async Task Search_DayLimit_IsOfEachPerson()
    {
        await SearchTenTimesAsync();
        var other = await _api.CreateSignedInClientAsync("bia@example.com", Token);

        Assert.AreEqual(HttpStatusCode.OK, (await PostAsync(client: other)).StatusCode);
    }

    [TestMethod]
    [DataRow(
        TutorFailure.AccountNotChosen,
        HttpStatusCode.Conflict,
        "Escolha qual IA vai buscar em \"Conectar IA\" e tente de novo.")]
    [DataRow(
        TutorFailure.AccountNotConnected,
        HttpStatusCode.Conflict,
        "A IA escolhida não está conectada. Abra \"Conectar IA\", veja o que falta e tente de novo.")]
    [DataRow(
        TutorFailure.WebSearchUnavailable,
        HttpStatusCode.Conflict,
        "A busca na internet só funciona com a sua assinatura do Claude ou do ChatGPT.")]
    [DataRow(
        TutorFailure.UsageLimit,
        HttpStatusCode.TooManyRequests,
        "Seu plano chegou ao limite de uso. Espere ele renovar ou troque de IA em \"Conectar IA\".")]
    [DataRow(TutorFailure.Interrupted, HttpStatusCode.BadGateway, "A busca parou no meio. Tente de novo.")]
    [DataRow(TutorFailure.Declined, HttpStatusCode.BadGateway, "A busca parou no meio. Tente de novo.")]
    public async Task Search_ModelGivesUp_SaysWhyAndSavesNothing(
        TutorFailure failure,
        HttpStatusCode status,
        string detail)
    {
        Find(CreateContest("Técnico"));
        _api.Tutor.Failure = new TutorModelException(failure);

        var response = await PostAsync();

        await AssertProblemAsync(status, detail, response);
        Assert.HasCount(1, _api.Tutor.Prompts);
        await AssertNothingWasSavedAsync();
    }

    [TestMethod]
    public async Task Search_ModelIsDown_HidesTheProvidersMessage()
    {
        var logs = new RecordingLoggerProvider();
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs))));
        var client = await SignInAsync(api.CreateClient(new() { BaseAddress = new Uri("https://localhost") }));
        Find(CreateContest("Concurso sigiloso"));
        _api.Tutor.Failure = new HttpRequestException("segredo do provedor");

        var response = await PostAsync(client: client);

        var problem = await AssertProblemAsync(HttpStatusCode.BadGateway, response);
        Assert.AreEqual("A busca parou no meio. Tente de novo.", problem.GetProperty("detail").GetString());
        Assert.DoesNotContain("segredo do provedor", problem.GetRawText());
        var written = string.Join('\n', logs.Lines);
        Assert.Contains($"The contest search failed: {nameof(HttpRequestException)}.", written);
        Assert.DoesNotContain("segredo do provedor", written);
        Assert.DoesNotContain("Concurso sigiloso", written);
        await AssertNothingWasSavedAsync();
    }

    [TestMethod]
    public async Task Search_TakesTooLong_StopsTheModelAfterThreeMinutes()
    {
        var clock = new ImpatientClock();
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(clock)));
        var client = await SignInAsync(api.CreateClient(new() { BaseAddress = new Uri("https://localhost") }));
        Find(CreateContest("Técnico"));
        _api.Tutor.NeverEnds = true;

        var response = await PostAsync(client: client);

        await AssertProblemAsync(HttpStatusCode.BadGateway, "A busca parou no meio. Tente de novo.", response);
        Assert.AreEqual(TimeSpan.FromMinutes(3), clock.LastWait);
        await _api.Tutor.Cancelled.WaitAsync(TimeSpan.FromSeconds(10), Token);
        await AssertNothingWasSavedAsync();
    }

    [TestMethod]
    public async Task Search_PersonLeaves_StopsTheModelAndSavesNothing()
    {
        Find(CreateContest("Técnico"));
        _api.Tutor.NeverEnds = true;
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Token);
        var search = _client.PostAsJsonAsync(SearchesUrl, new { region = "SP", area = "Courts" }, leaving.Token);
        while (_api.Tutor.Prompts.Count == 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), Token);
        }

        await leaving.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => search);
        await _api.Tutor.Cancelled.WaitAsync(TimeSpan.FromSeconds(10), Token);
        await AssertNothingWasSavedAsync();
    }

    [TestMethod]
    [DataRow("""{"region":99,"area":"Any"}""", "region")]
    [DataRow("""{"region":"SP","area":99}""", "area")]
    public async Task Search_ValueOutsideTheList_IsNamedInTheErrors(string body, string expected)
    {
        var response = await PostBodyAsync(body);

        var problem = await AssertProblemAsync(HttpStatusCode.BadRequest, response);
        var field = Assert.ContainsSingle(problem.GetProperty("errors").EnumerateObject());
        Assert.AreEqual(expected, field.Name, ignoreCase: true);
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    [DataRow("""{"region":"XX","area":"Any"}""")]
    [DataRow("""{"region":"SP","area":"Cooking"}""")]
    [DataRow("""{"region":null,"area":"Any"}""")]
    [DataRow("""{"region":"SP"}""")]
    [DataRow("""{"area":"Any"}""")]
    [DataRow("{}")]
    [DataRow("{broken")]
    public async Task Search_MalformedBody_Returns400(string body)
    {
        var response = await PostBodyAsync(body);

        await AssertProblemAsync(HttpStatusCode.BadRequest, response);
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    [DataRow("?region=XX")]
    [DataRow("?region=99")]
    [DataRow("?area=Cooking")]
    [DataRow("?area=99")]
    public async Task Get_InvalidFilter_Returns400(string query)
    {
        await AssertProblemAsync(HttpStatusCode.BadRequest, await _client.GetAsync($"{Url}{query}", Token));
    }

    private static JsonObject CreateContest(string name, string region = "SP", string? url = null) =>
        CreateContest(name, Today.AddDays(10), region, url);

    private static JsonObject CreateContest(
        string name,
        DateOnly? deadline,
        string region = "SP",
        string? url = null) => new()
        {
            ["name"] = name,
            ["organization"] = Organization,
            ["region"] = region,
            ["status"] = "Open",
            ["board"] = null,
            ["registrationEndsOn"] = deadline?.ToString("O", CultureInfo.InvariantCulture),
            ["vacancies"] = null,
            ["salary"] = null,
            ["sourceUrl"] = url ?? "https://example.com/tecnico",
        };

    private static string GetDecisionUrl(Guid id) => $"{Url}/contests/{id}/decision";

    private static void AssertNames(string[] expected, Radar radar) =>
        CollectionAssert.AreEqual(expected, radar.Contests.Select(contest => contest.Name).ToArray());

    private static void AssertSameNames(string[] expected, Radar radar) =>
        CollectionAssert.AreEquivalent(expected, radar.Contests.Select(contest => contest.Name).ToArray());

    private void Find(params JsonObject[] contests)
    {
        _api.Tutor.FoundPages =
        [
            .. contests.Select(contest => contest["sourceUrl"]?.GetValue<string>()).OfType<string>(),
        ];
        _api.Tutor.SearchReply = new JsonObject { ["contests"] = new JsonArray([.. contests]) }.ToJsonString();
    }

    private async Task<HttpClient> SignInAsync(HttpClient client)
    {
        var token = await _api.RequestTokenAsync(client, Email, Token);
        var response = await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, Token);
        response.EnsureSuccessStatusCode();
        return client;
    }

    private async Task<Radar> GetAsync(string query = "", HttpClient? client = null) =>
        (await (client ?? _client).GetFromJsonAsync<Radar>($"{Url}{query}", Token))!;

    private Task<HttpResponseMessage> PostAsync(
        string region = "SP",
        string area = "Courts",
        HttpClient? client = null) =>
        (client ?? _client).PostAsJsonAsync(SearchesUrl, new { region, area }, Token);

    private async Task<HttpResponseMessage> PostBodyAsync(string body)
    {
        using var content = new StringContent(body, mediaType: new("application/json"));
        return await _client.PostAsync(SearchesUrl, content, Token);
    }

    private async Task<Radar> SearchAsync(string region = "SP", string area = "Courts", HttpClient? client = null)
    {
        var response = await PostAsync(region, area, client);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Radar>(Token))!;
    }

    private async Task SearchTenTimesAsync()
    {
        for (var count = 0; count < 10; count++)
        {
            await SearchAsync();
        }
    }

    private Task<HttpResponseMessage> PutDecisionAsync(HttpClient client, string url, string decision) =>
        client.PutAsJsonAsync(url, new { decision }, Token);

    private async Task DecideAsync(Radar radar, string name, string decision)
    {
        var id = radar.Contests.Single(contest => contest.Name == name).Id;
        var response = await PutDecisionAsync(_client, GetDecisionUrl(id), decision);
        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
    }

    private async Task<JsonElement> AssertProblemAsync(HttpStatusCode expected, HttpResponseMessage response)
    {
        Assert.AreEqual(expected, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.AreEqual((int)expected, problem.GetProperty("status").GetInt32());
        return problem;
    }

    private async Task AssertProblemAsync(HttpStatusCode expected, string detail, HttpResponseMessage response)
    {
        var problem = await AssertProblemAsync(expected, response);
        Assert.AreEqual(detail, problem.GetProperty("detail").GetString());
    }

    private async Task AssertNothingWasSavedAsync()
    {
        await using var db = _api.CreateContext();
        Assert.IsFalse(await db.RadarContests.AnyAsync(Token));
        Assert.IsNull((await db.RadarSearches.SingleAsync(Token)).CompletedAt);
    }

    private sealed record Radar(string? Region, string? Area, DateTimeOffset? SearchedAt, List<Contest> Contests);

    private sealed record Contest(
        Guid Id,
        string Name,
        string Organization,
        string Region,
        string Status,
        string? Board,
        DateOnly? RegistrationEndsOn,
        bool IsRegistrationOver,
        int? Vacancies,
        string? Salary,
        string SourceUrl,
        bool IsSourceOfficial,
        string? Decision);
}

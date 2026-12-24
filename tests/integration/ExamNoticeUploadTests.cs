using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Passway.Api.Tutor;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

[TestClass]
public sealed class ExamNoticeUploadTests(TestContext testContext)
{
    private const string Ana = "ana@example.com";

    private const string Bia = "bia@example.com";

    private const string Url = "/api/exam-notice-draft";

    private const string AnalysisUrl = $"{Url}/analysis";

    private const string ConfirmationUrl = $"{Url}/confirmation";

    private const string Reply = """
        {"items":[
          {"id":"1.1","topics":[{"match":"same","slug":"crase"}]},
          {"id":"1.2","topics":[{"match":"similar","slug":"sintaxe","name":"Pontuação","difference":"Pede sinais."}]},
          {"id":"2.1","topics":[{"match":"same","slug":"atos"}]},
          {"id":"2.2","topics":[{"match":"new","name":"Licitações"}]}],
         "subjects":[{"id":"1","slug":"portugues"},{"id":"2","slug":"inventada"}],
         "facts":[
          {"field":"acronym","value":"CME","excerpt":"EDITAL Nº 1 - CME"},
          {"field":"organization","value":"Câmara Municipal Exemplo","excerpt":"CÂMARA MUNICIPAL EXEMPLO - CME"},
          {"field":"board","value":"Banca Exemplo","excerpt":"executado pela Banca Exemplo"},
          {"field":"year","value":"2027","excerpt":"DE 10 DE JANEIRO DE 2027"},
          {"field":"durationMinutes","value":"240","excerpt":"a duração de 4 horas"},
          {"field":"minimumScore","value":"40","excerpt":"nota mínima de 40 pontos"},
          {"field":"commonQuestionCount","value":"50","excerpt":"(P1) Objetiva Conhecimentos Básicos 50"},
          {"field":"specificQuestionCount","value":"70","excerpt":"(P2) Objetiva Conhecimentos Específicos 70"}]}
        """;

    private ApiFactory _api = null!;
    private HttpClient _ana = null!;

    private CancellationToken Token => testContext.CancellationToken;

    [TestInitialize]
    public async Task StartAsync()
    {
        _api = await ApiFactory.CreateAsync(Token);
        AssistantScenario.MoveTo(_api, AssistantScenario.Monday, 8);
        await SampleData.LoadAsync(_api, [SampleData.Court, SampleData.Agency, SampleData.Council], [], Token);
        _api.Tutor.Pieces = [Reply];
        _ana = await _api.CreateSignedInClientAsync(Ana, Token);
    }

    [TestCleanup]
    public async Task StopAsync() => await _api.DisposeAsync();

    [TestMethod]
    public async Task Get_BeforeAnyUpload_Returns404() => await AssertNoDraftAsync(_ana);

    [TestMethod]
    public async Task Upload_ListsThePositionsAndCanBeReopened()
    {
        var response = await UploadAsync(_ana);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync(Token));
        var draft = await GetDraftAsync();
        Assert.AreEqual(2, draft["pageCount"]!.GetValue<int>());
        Assert.AreEqual(
            """[{"number":1,"name":"Analista"},{"number":2,"name":"T\u00E9cnico"}]""",
            draft["positions"]!.ToJsonString());
        Assert.IsNull(draft["review"]);
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Upload_NotAPdf_Returns422()
    {
        var response = await SendPdfAsync(_ana, "isto não é um PDF"u8.ToArray());

        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "Não deu para abrir o PDF.");
    }

    [TestMethod]
    public async Task Upload_WithoutText_Returns422()
    {
        var response = await SendPdfAsync(_ana, NoticePdf.Create(string.Empty));

        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "Este PDF só tem imagens");
    }

    [TestMethod]
    public async Task Upload_TooManyPages_Returns422()
    {
        var response = await SendPdfAsync(_ana, NoticePdf.Create([.. Enumerable.Repeat("Texto", 301)]));

        await AssertProblemAsync(response, HttpStatusCode.UnprocessableEntity, "O PDF passa de 300 páginas.");
    }

    [TestMethod]
    public async Task Upload_TooLarge_Returns413()
    {
        var response = await SendPdfAsync(_ana, new byte[(20 * 1024 * 1024) + 1]);

        await AssertProblemAsync(response, HttpStatusCode.RequestEntityTooLarge, "O PDF passa de 20 MB.");
    }

    [TestMethod]
    public async Task Upload_Refused_KeepsTheDraftAlreadyOpen()
    {
        await UploadAsync(_ana);

        await SendPdfAsync(_ana, "defeito"u8.ToArray());

        Assert.AreEqual(2, (await GetDraftAsync())["pageCount"]!.GetValue<int>());
    }

    [TestMethod]
    public async Task Draft_BelongsToOnePerson()
    {
        await UploadAsync(_ana);
        var bia = await _api.CreateSignedInClientAsync(Bia, Token);

        await AssertNoDraftAsync(bia);
        Assert.AreEqual(HttpStatusCode.NotFound, (await AnalyzeAsync(bia)).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, (await bia.DeleteAsync(Url, Token)).StatusCode);

        await GetDraftAsync();
    }

    [TestMethod]
    public async Task Draft_AfterSevenDays_IsGone()
    {
        await UploadAsync(_ana);
        _api.Clock.Now += TimeSpan.FromDays(7);
        var bia = await _api.CreateSignedInClientAsync(Bia, Token);
        _ana = await _api.CreateSignedInClientAsync(Ana, Token);

        await AssertNoDraftAsync(_ana);
        await UploadAsync(bia);

        await using var db = _api.CreateContext();
        Assert.AreEqual(1, await db.ExamNoticeDrafts.CountAsync(Token));
    }

    [TestMethod]
    public async Task Discard_RemovesTheDraft()
    {
        await UploadAsync(_ana);

        var response = await _ana.DeleteAsync(Url, Token);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        await AssertNoDraftAsync(_ana);
    }

    [TestMethod]
    public async Task Analyze_ComparesTheItemsOfThePosition()
    {
        var review = await CreateReviewAsync();

        Assert.AreEqual("Analista", review["positionName"]!.GetValue<string>());
        CollectionAssert.AreEqual(
            new[] { "1.1 Same crase", "1.2 Similar sintaxe Pontuação", "1.3", "2.1 Same atos", "2.2 New Licitações" },
            GetItems(review).Select(Describe).ToArray());
        CollectionAssert.AreEqual(
            new[] { """{"name":"Atualidades","text":"1 Temas."}""" },
            review["skippedSubjects"]!.AsArray().Select(subject => subject!.ToJsonString()).ToArray());
        var crase = review["knownTopics"]!.AsArray().Single(topic => topic!["slug"]!.GetValue<string>() == "crase")!;
        Assert.AreEqual("Agência", crase["examNoticeName"]!.GetValue<string>());
        Assert.AreEqual("Crase", crase["text"]!.GetValue<string>());
        Assert.AreEqual(review.ToJsonString(), (await GetDraftAsync())["review"]!.ToJsonString());
    }

    [TestMethod]
    public async Task Analyze_KeepsOnlyRulesTheNoticeProves()
    {
        var review = await CreateReviewAsync();

        var rules = review["rules"]!;
        Assert.AreEqual("CME 2027: Analista", rules["name"]!.GetValue<string>());
        Assert.AreEqual("Câmara Municipal Exemplo", rules["organization"]!.GetValue<string>());
        Assert.AreEqual("Banca Exemplo", rules["board"]!.GetValue<string>());
        Assert.AreEqual(240, rules["durationMinutes"]!.GetValue<int>());
        Assert.IsNull(rules["minimumScore"]);
        Assert.IsNull(rules["wrongAnswerPenalty"]);
        var subjects = review["subjects"]!.AsArray();
        CollectionAssert.AreEqual(
            new[] { 50, 70 },
            subjects.Select(subject => subject!["questionCount"]!.GetValue<int>()).ToArray());
        Assert.IsTrue(subjects.All(subject => subject!["isQuestionCountEstimated"]!.GetValue<bool>()));
    }

    [TestMethod]
    public async Task Analyze_SendsTheContentAndNothingAboutThePerson()
    {
        await CreateReviewAsync();

        var prompt = Assert.ContainsSingle(_api.Tutor.Prompts);
        Assert.IsEmpty(prompt.Tools);
        Assert.IsFalse(prompt.CanSearchWeb);
        Assert.AreEqual(16_000, prompt.MaxReplyTokens);
        Assert.Contains("[1.2] 2 Pontuação.", prompt.Message);
        Assert.Contains("crase (Crase)", prompt.Message);
        Assert.Contains("CARGO: Analista", prompt.Message);
        Assert.DoesNotContain("] 1 Protocolo", prompt.Message);
        Assert.DoesNotContain(Ana, prompt.Message);
    }

    [TestMethod]
    public async Task Analyze_NeverSendsTopicsOfSomebodyElse()
    {
        await _api.CreateSignedInClientAsync(Bia, Token);
        await _api.AddOwnNoticeAsync(Bia, "bia-notice", Token);

        var review = await CreateReviewAsync();

        Assert.DoesNotContain("bia-notice", Assert.ContainsSingle(_api.Tutor.Prompts).Message);
        Assert.DoesNotContain("bia-notice", review.ToJsonString());
    }

    [TestMethod]
    public async Task Analyze_PagesChosenByHand_UsesOnlyThem()
    {
        await UploadAsync(_ana);

        var response = await AnalyzeAsync(_ana, new { positionName = "Meu cargo", firstPage = 2, lastPage = 2 });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync(Token));
        Assert.AreEqual("Meu cargo", (await GetDraftAsync())["review"]!["positionName"]!.GetValue<string>());
    }

    [TestMethod]
    [DataRow("""{}""", "Escolha um cargo")]
    [DataRow("""{"positionName":"Meu cargo"}""", "Escolha um cargo")]
    [DataRow("""{"positionNumber":9}""", "Este cargo não está no edital")]
    [DataRow("""{"positionName":"Meu cargo","firstPage":9,"lastPage":10}""", "Não achei conteúdo nessas páginas")]
    [DataRow("""{"positionName":"Meu cargo","firstPage":2,"lastPage":1}""", "Não achei conteúdo nessas páginas")]
    public async Task Analyze_WithoutAPosition_Returns400AndSpendsNothing(string body, string detail)
    {
        await UploadAsync(_ana);

        var response = await AnalyzeAsync(_ana, JsonNode.Parse(body)!);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, detail);
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Analyze_MoreItemsThanTheReplyFits_Returns400AndSpendsNothing()
    {
        var sentences = Enumerable.Repeat("Tema.", 40);
        var lines = Enumerable.Repeat(string.Join(' ', sentences), 7);
        await SendPdfAsync(_ana, NoticePdf.Create(string.Join('\n', lines)));

        var response = await AnalyzeAsync(_ana, new { positionName = "Meu cargo", firstPage = 1, lastPage = 1 });

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "Essas páginas têm conteúdo demais.");
        Assert.IsEmpty(_api.Tutor.Prompts);
    }

    [TestMethod]
    public async Task Analyze_SixthTimeInADay_Returns429()
    {
        _api.Tutor.Failure = new HttpRequestException();
        await UploadAsync(_ana);
        for (var time = 0; time < 5; time++)
        {
            Assert.AreEqual(HttpStatusCode.BadGateway, (await AnalyzeAsync(_ana)).StatusCode);
        }

        _api.Tutor.Failure = null;
        await AssertProblemAsync(
            await AnalyzeAsync(_ana), HttpStatusCode.TooManyRequests, "Você chegou ao limite de 5 comparações");

        _api.Clock.Now += TimeSpan.FromDays(1);
        Assert.AreEqual(HttpStatusCode.OK, (await AnalyzeAsync(_ana)).StatusCode);
    }

    [TestMethod]
    [DataRow(TutorFailure.AccountNotChosen, HttpStatusCode.Conflict, "Escolha qual IA vai comparar")]
    [DataRow(TutorFailure.AccountNotConnected, HttpStatusCode.Conflict, "A IA escolhida não está conectada.")]
    [DataRow(TutorFailure.UsageLimit, HttpStatusCode.TooManyRequests, "Seu plano chegou ao limite de uso.")]
    [DataRow(TutorFailure.Interrupted, HttpStatusCode.BadGateway, "A comparação parou no meio.")]
    public async Task Analyze_AiFailure_SaysWhatHappened(
        TutorFailure failure,
        HttpStatusCode status,
        string detail)
    {
        await UploadAsync(_ana);
        _api.Tutor.Failure = new TutorModelException(failure);

        await AssertProblemAsync(await AnalyzeAsync(_ana), status, detail);
        Assert.IsNull((await GetDraftAsync())["review"]);
    }

    [TestMethod]
    [DataRow("não sei")]
    [DataRow("""{"items":[]}""")]
    [DataRow("""{"items":[{"id":"1.1","topics":[""")]
    [DataRow("""{"items":3,"subjects":"x","facts":{}}""")]
    [DataRow("""{"items":[{"id":"1.1","topics":[{"match":"new","name":"\ud83d"}]}]}""")]
    public async Task Analyze_UnreadableReply_Returns502(string reply)
    {
        await UploadAsync(_ana);
        _api.Tutor.Pieces = [reply];

        await AssertProblemAsync(await AnalyzeAsync(_ana), HttpStatusCode.BadGateway, "A comparação parou no meio.");
    }

    [TestMethod]
    public async Task Analyze_DraftReplacedMeanwhile_DropsTheLateAnswer()
    {
        await UploadAsync(_ana);
        _api.Tutor.BeforeReply = async () => await UploadAsync(_ana);

        await AssertProblemAsync(await AnalyzeAsync(_ana), HttpStatusCode.Conflict, "Este edital mudou em outra aba.");
        Assert.IsNull((await GetDraftAsync())["review"]);
    }

    [TestMethod]
    public async Task Analyze_PersonLeaves_StopsTheModel()
    {
        await UploadAsync(_ana);
        _api.Tutor.NeverEnds = true;
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Token);

        var request = _ana.PostAsJsonAsync(AnalysisUrl, new { positionNumber = 1 }, leaving.Token);
        while (_api.Tutor.Prompts.Count == 0 && !request.IsCompleted)
        {
            await Task.Delay(10, Token);
        }

        await leaving.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => request);
        await _api.Tutor.Cancelled.WaitAsync(TimeSpan.FromSeconds(10), Token);
    }

    [TestMethod]
    public async Task Log_NeverHasTheNoticeNorTheReply()
    {
        var logs = new RecordingLoggerProvider();
        await using var api = _api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddLogging(logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(logs))));
        var client = api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var token = await _api.RequestTokenAsync(client, Ana, Token);
        (await client.PostAsJsonAsync("/api/auth/magic-link/verify", new { token }, Token)).EnsureSuccessStatusCode();
        await SendPdfAsync(client, "segredo do arquivo"u8.ToArray());
        await UploadAsync(client);
        _api.Tutor.Pieces = ["segredo da resposta"];

        await AnalyzeAsync(client);

        var written = string.Join('\n', logs.Lines);
        Assert.Contains("UnreadableReply", written);
        Assert.DoesNotContain("segredo", written);
        Assert.DoesNotContain("Pontuação", written);
    }

    [TestMethod]
    public async Task Confirm_AddsTheNoticeAndStartsStudying()
    {
        var added = await AddAsync(Accept(await CreateReviewAsync()));

        Assert.IsTrue(added["isStudying"]!.GetValue<bool>());
        var notice = await GetAsync($"/api/exam-notices/{added["slug"]!.GetValue<string>()}");
        Assert.AreEqual("CME 2027: Analista", notice["name"]!.GetValue<string>());
        Assert.IsTrue(notice["isOwn"]!.GetValue<bool>());
        CollectionAssert.AreEqual(
            new[] { "Língua Portuguesa", "Direito Administrativo" },
            notice["subjects"]!.AsArray().Select(subject => subject!["name"]!.GetValue<string>()).ToArray());
        CollectionAssert.AreEqual(
            new[] { "1 Crase.: Crase", "2 Pontuação.: Pontuação", "1 Atos administrativos.: Atos administrativos", "2 Licitações.: Licitações" },
            notice["subjects"]!.AsArray()
                .SelectMany(subject => subject!["items"]!.AsArray())
                .Select(item => $"{item!["text"]}: {string.Join(", ", item["topics"]!.AsArray().Select(topic => topic!["name"]))}")
                .ToArray());
        await AssertNoDraftAsync(_ana);
        var goals = await _ana.GetFromJsonAsync<JsonArray>("/api/study-goals", Token);
        Assert.HasCount(1, goals!);
    }

    [TestMethod]
    public async Task Confirm_ReusesSharedTopicsAndKeepsTheNewOnesPrivate()
    {
        await AddAsync(Accept(await CreateReviewAsync()));

        await using var db = _api.CreateContext();
        var ownTopics = await db.Topics.Where(topic => topic.OwnerId != null)
            .Select(topic => new { topic.Name, Subject = topic.Subject.Slug })
            .OrderBy(topic => topic.Name)
            .ToListAsync(Token);
        CollectionAssert.AreEqual(
            new[] { "Licitações direito", "Pontuação portugues" },
            ownTopics.Select(topic => $"{topic.Name} {topic.Subject}").ToArray());
        var similarity = await db.TopicSimilarities
            .Select(pair => new { pair.Topic.Name, Known = pair.KnownTopic.Slug, pair.Difference })
            .SingleAsync(Token);
        Assert.AreEqual("Pontuação sintaxe Pede sinais.", $"{similarity.Name} {similarity.Known} {similarity.Difference}");
        Assert.IsFalse(await db.Subjects.AnyAsync(subject => subject.OwnerId != null, Token));
    }

    [TestMethod]
    public async Task Confirm_SameNewNameInTwoItems_IsOneTopic()
    {
        var confirmation = Accept(await CreateReviewAsync());
        SetTopic(confirmation, "1.1", new JsonObject { ["match"] = "New", ["name"] = "coesão  TEXTUAL" });
        SetTopic(confirmation, "1.3", new JsonObject { ["match"] = "New", ["name"] = "Coesão textual" });

        await AddAsync(confirmation);

        await using var db = _api.CreateContext();
        Assert.AreEqual(3, await db.Topics.CountAsync(topic => topic.OwnerId != null, Token));
    }

    [TestMethod]
    public async Task Confirm_SubjectWithoutContent_IsLeftOut()
    {
        var confirmation = Accept(await CreateReviewAsync());
        var subject = confirmation["subjects"]![0]!;
        subject["questionCount"] = 0;
        foreach (var item in subject["items"]!.AsArray())
        {
            item!["isNotContent"] = true;
            item["topics"] = new JsonArray();
        }

        var added = await AddAsync(confirmation);

        var notice = await GetAsync($"/api/exam-notices/{added["slug"]!.GetValue<string>()}");
        Assert.HasCount(1, notice["subjects"]!.AsArray());
    }

    [TestMethod]
    public async Task Confirm_WithThreeGoals_AddsWithoutStudying()
    {
        var scenario = new StudyScenario(_api, _ana, Token);
        foreach (var slug in new[] { "court", "agency", "council" })
        {
            await scenario.StudyForAsync(slug);
        }

        var added = await AddAsync(Accept(await CreateReviewAsync()));

        Assert.IsFalse(added["isStudying"]!.GetValue<bool>());
        await GetAsync($"/api/exam-notices/{added["slug"]!.GetValue<string>()}");
    }

    [TestMethod]
    public async Task Confirm_ItemLeftOut_Returns400()
    {
        var confirmation = Accept(await CreateReviewAsync());
        var undecided = GetItems(confirmation).Single(item => item["id"]!.GetValue<string>() == "1.3");
        undecided["isNotContent"] = false;

        await AssertRefusedAsync(confirmation, HttpStatusCode.BadRequest, "Falta decidir algum item.");
    }

    [TestMethod]
    public async Task Confirm_ItemMissing_Returns400()
    {
        var confirmation = Accept(await CreateReviewAsync());
        confirmation["subjects"]![0]!["items"]!.AsArray().RemoveAt(2);

        await AssertRefusedAsync(confirmation, HttpStatusCode.BadRequest, "Falta decidir algum item.");
    }

    [TestMethod]
    [DataRow("""{"match":"Same","slug":"bia-notice-topic"}""")]
    [DataRow("""{"match":"Same","slug":"inventado"}""")]
    [DataRow("""{"match":"Similar","slug":"atos","name":"Crase avançada"}""")]
    [DataRow("""{"match":"New","name":"  "}""")]
    [DataRow("""{"match":"New"}""")]
    public async Task Confirm_InvalidTopic_Returns400(string topic)
    {
        await _api.CreateSignedInClientAsync(Bia, Token);
        await _api.AddOwnNoticeAsync(Bia, "bia-notice", Token);
        var confirmation = Accept(await CreateReviewAsync());
        SetTopic(confirmation, "1.1", JsonNode.Parse(topic)!);

        await AssertRefusedAsync(confirmation, HttpStatusCode.BadRequest, "Falta decidir algum item.");
    }

    [TestMethod]
    [DataRow("CEBRASPE")]
    [DataRow("Centro Brasileiro de Pesquisa em Avaliação (Cebraspe)")]
    public async Task Confirm_BoardOfAKnownExam_UsesItsSpelling(string board)
    {
        await using var db = _api.CreateContext();
        db.Exams.Add(new Exam
        {
            Slug = "prova",
            Board = "Cebraspe",
            Organization = "Tribunal",
            Position = "Analista",
            Year = 2026,
            SourceUrl = "https://example.com/prova.pdf",
        });
        await db.SaveChangesAsync(Token);
        var confirmation = Accept(await CreateReviewAsync());
        confirmation["rules"]!["board"] = board;

        await AddAsync(confirmation);

        Assert.AreEqual("Cebraspe", (await db.ExamNotices.SingleAsync(notice => notice.OwnerId != null, Token)).Board);
    }

    [TestMethod]
    [DataRow("name")]
    [DataRow("organization")]
    [DataRow("board")]
    public async Task Confirm_BlankRule_Returns400(string field)
    {
        var confirmation = Accept(await CreateReviewAsync());
        confirmation["rules"]![field] = "    ";

        Assert.AreEqual(HttpStatusCode.BadRequest, (await ConfirmAsync(confirmation)).StatusCode);
    }

    [TestMethod]
    public async Task Confirm_WithoutQuestions_Returns400()
    {
        var confirmation = Accept(await CreateReviewAsync());
        foreach (var subject in confirmation["subjects"]!.AsArray())
        {
            subject!["questionCount"] = 0;
        }

        await AssertRefusedAsync(confirmation, HttpStatusCode.BadRequest, "Diga quantas questões a prova tem.");
    }

    [TestMethod]
    public async Task Confirm_OldComparison_Returns409()
    {
        var old = Accept(await CreateReviewAsync());
        await AnalyzeAsync(_ana);

        await AssertRefusedAsync(old, HttpStatusCode.Conflict, "Este edital mudou em outra aba.");
    }

    [TestMethod]
    public async Task Confirm_Twice_AddsOnce()
    {
        var confirmation = Accept(await CreateReviewAsync());

        var responses = await Task.WhenAll(ConfirmAsync(confirmation), ConfirmAsync(confirmation));

        Assert.IsTrue(responses.All(response => response.StatusCode == HttpStatusCode.Created));
        Assert.AreEqual(
            await responses[0].Content.ReadAsStringAsync(Token),
            await responses[1].Content.ReadAsStringAsync(Token));
        await using var db = _api.CreateContext();
        Assert.AreEqual(1, await db.ExamNotices.CountAsync(notice => notice.OwnerId != null, Token));
    }

    [TestMethod]
    public async Task Confirm_AgainAfterRemovingTheNotice_DoesNotBringItBack()
    {
        var confirmation = Accept(await CreateReviewAsync());
        var added = await AddAsync(confirmation);
        (await _ana.DeleteAsync($"/api/exam-notices/{added["slug"]!.GetValue<string>()}", Token)).EnsureSuccessStatusCode();

        Assert.AreEqual(HttpStatusCode.NotFound, (await ConfirmAsync(confirmation)).StatusCode);
    }

    [TestMethod]
    public async Task Confirm_GoalFailsToSave_KeepsNothingAndCanBeSentAgain()
    {
        var confirmation = Accept(await CreateReviewAsync());
        await using var db = _api.CreateContext();
        await db.Database.ExecuteSqlAsync(
            $"""ALTER TABLE "StudyGoals" ADD CONSTRAINT "Broken" CHECK ("Priority" = 'none') NOT VALID""", Token);

        Assert.AreEqual(HttpStatusCode.InternalServerError, (await ConfirmAsync(confirmation)).StatusCode);

        Assert.IsFalse(await db.ExamNotices.AnyAsync(notice => notice.OwnerId != null, Token));
        await db.Database.ExecuteSqlAsync($"""ALTER TABLE "StudyGoals" DROP CONSTRAINT "Broken" """, Token);
        await AddAsync(confirmation);
    }

    [TestMethod]
    public async Task AddedNotice_IsComparedWithTheNextOne()
    {
        await AddAsync(Accept(await CreateReviewAsync()));

        var review = await CreateReviewAsync();

        var known = review["knownTopics"]!.AsArray().Single(topic => topic!["name"]!.GetValue<string>() == "Licitações")!;
        Assert.AreEqual("CME 2027: Analista", known["examNoticeName"]!.GetValue<string>());
        Assert.AreEqual("2 Licitações.", known["text"]!.GetValue<string>());
    }

    private static IEnumerable<JsonNode> GetItems(JsonNode review) =>
        review["subjects"]!.AsArray().SelectMany(subject => subject!["items"]!.AsArray()).Select(item => item!);

    private static string Describe(JsonNode item) => string.Join(
        ' ',
        new[] { item["id"]!.GetValue<string>() }.Concat(item["topics"]!.AsArray().SelectMany(topic =>
            new[] { topic!["match"], topic["slug"], topic["name"] }
                .Where(value => value is not null)
                .Select(value => value!.GetValue<string>()))));

    private static JsonObject Accept(JsonNode review) => new()
    {
        ["reviewId"] = review["id"]!.GetValue<string>(),
        ["rules"] = new JsonObject
        {
            ["name"] = review["rules"]!["name"]!.GetValue<string>(),
            ["organization"] = "Câmara Municipal Exemplo",
            ["board"] = "Banca Exemplo",
            ["year"] = 2027,
            ["examDate"] = "2027-06-20",
            ["durationMinutes"] = 180,
            ["officialDurationMinutes"] = 240,
            ["wrongAnswerPenalty"] = 0.5,
            ["minimumScore"] = null,
        },
        ["subjects"] = new JsonArray([.. review["subjects"]!.AsArray().Select(subject => new JsonObject
        {
            ["id"] = subject!["id"]!.GetValue<string>(),
            ["questionCount"] = subject["questionCount"]!.GetValue<int>(),
            ["isQuestionCountEstimated"] = subject["isQuestionCountEstimated"]!.GetValue<bool>(),
            ["weight"] = 1,
            ["items"] = new JsonArray([.. subject["items"]!.AsArray().Select(item => new JsonObject
            {
                ["id"] = item!["id"]!.GetValue<string>(),
                ["isNotContent"] = item["topics"]!.AsArray().Count == 0,
                ["topics"] = item["topics"]!.DeepClone(),
            })]),
        })]),
    };

    private static void SetTopic(JsonNode confirmation, string itemId, JsonNode topic)
    {
        var item = GetItems(confirmation).Single(item => item["id"]!.GetValue<string>() == itemId);
        item["isNotContent"] = false;
        item["topics"] = new JsonArray(topic);
    }

    private async Task<JsonNode> CreateReviewAsync()
    {
        await UploadAsync(_ana);
        var response = await AnalyzeAsync(_ana);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync(Token));
        return (await response.Content.ReadFromJsonAsync<JsonNode>(Token))!["review"]!;
    }

    private Task<HttpResponseMessage> UploadAsync(HttpClient client) =>
        SendPdfAsync(client, NoticePdf.Create(NoticePdf.FirstPage, NoticePdf.SecondPage));

    private Task<HttpResponseMessage> SendPdfAsync(HttpClient client, byte[] pdf)
    {
        var content = new ByteArrayContent(pdf);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return client.PostAsync(Url, content, Token);
    }

    private Task<HttpResponseMessage> AnalyzeAsync(HttpClient client, object? body = null) =>
        client.PostAsJsonAsync(AnalysisUrl, body ?? new { positionNumber = 1 }, Token);

    private Task<HttpResponseMessage> ConfirmAsync(JsonNode confirmation) =>
        _ana.PostAsJsonAsync(ConfirmationUrl, confirmation, Token);

    private async Task<JsonNode> AddAsync(JsonNode confirmation)
    {
        var response = await ConfirmAsync(confirmation);
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode, await response.Content.ReadAsStringAsync(Token));
        return (await response.Content.ReadFromJsonAsync<JsonNode>(Token))!;
    }

    private async Task<JsonNode> GetAsync(string url) => (await _ana.GetFromJsonAsync<JsonNode>(url, Token))!;

    private Task<JsonNode> GetDraftAsync() => GetAsync(Url);

    private async Task AssertNoDraftAsync(HttpClient client) =>
        Assert.AreEqual(HttpStatusCode.NotFound, (await client.GetAsync(Url, Token)).StatusCode);

    private async Task AssertRefusedAsync(JsonNode confirmation, HttpStatusCode status, string detail)
    {
        await AssertProblemAsync(await ConfirmAsync(confirmation), status, detail);
        await using var db = _api.CreateContext();
        Assert.IsFalse(await db.ExamNotices.AnyAsync(notice => notice.Organization == "Câmara Municipal Exemplo", Token));
    }

    private async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        var body = await response.Content.ReadAsStringAsync(Token);
        Assert.AreEqual(status, response.StatusCode, body);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith(detail, JsonDocument.Parse(body).RootElement.GetProperty("detail").GetString());
    }
}

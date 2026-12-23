using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Passway.Api.Auth;
using Passway.Data.Entities;

namespace Passway.Api.MockExams;

internal static class MockExamEndpoints
{
    public static void MapMockExams(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/mock-exams")
            .WithTags("MockExams")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", GetOptionsAsync)
            .WithName("GetMockExamOverview")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/", StartAsync)
            .WithName("StartMockExam")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapGet("/{id:guid}", GetAsync)
            .WithName("GetMockExam")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("/{id:guid}", DiscardAsync)
            .WithName("DiscardMockExam")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{id:guid}/questions/{position:int}/choice", SetChoiceAsync)
            .WithName("SetMockExamChoice")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapDelete("/{id:guid}/questions/{position:int}/choice", ClearChoiceAsync)
            .WithName("ClearMockExamChoice")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{id:guid}/submission", SubmitAsync)
            .WithName("SubmitMockExam")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapGet("/{id:guid}/result", GetResultAsync)
            .WithName("GetMockExamResult")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<MockExamOptionsResponse>, NotFound, ProblemHttpResult>> GetOptionsAsync(
        string? examNotice,
        ClaimsPrincipal user,
        MockExamService mockExams,
        CancellationToken cancellationToken)
    {
        var (options, error) = await mockExams.GetOptionsAsync(user.GetUserId(), examNotice, cancellationToken);

        return options is not null ? TypedResults.Ok(options)
            : error is null or MockExamError.NotFound ? TypedResults.NotFound()
            : ToProblem(error.Value);
    }

    private static async Task<Results<Created<MockExamStartedResponse>, NotFound, ProblemHttpResult>> StartAsync(
        StartMockExamRequest request,
        ClaimsPrincipal user,
        MockExamService mockExams,
        CancellationToken cancellationToken)
    {
        var userId = user.GetUserId();
        var (id, error) = request.Kind == MockExamKind.FullExam
            ? await mockExams.StartFullExamAsync(userId, request.ExamNoticeSlug, cancellationToken)
            : await mockExams.StartShortExamAsync(
                userId,
                request.ExamNoticeSlug,
                request.QuestionCount,
                cancellationToken);

        return error switch
        {
            null => TypedResults.Created($"/api/mock-exams/{id}", new MockExamStartedResponse(id)),
            MockExamError.NotFound => TypedResults.NotFound(),
            { } other => ToProblem(other),
        };
    }

    private static async Task<Results<Ok<MockExamResponse>, NotFound, ProblemHttpResult>> GetAsync(
        Guid id,
        ClaimsPrincipal user,
        MockExamService mockExams,
        CancellationToken cancellationToken)
    {
        var (mockExam, error) = await mockExams.GetAsync(user.GetUserId(), id, cancellationToken);

        return mockExam is not null ? TypedResults.Ok(mockExam)
            : error is null or MockExamError.NotFound ? TypedResults.NotFound()
            : ToProblem(error.Value);
    }

    private static async Task<Results<Ok<MockExamResultResponse>, NotFound, ProblemHttpResult>> GetResultAsync(
        Guid id,
        ClaimsPrincipal user,
        MockExamService mockExams,
        CancellationToken cancellationToken)
    {
        var (result, error) = await mockExams.GetResultAsync(user.GetUserId(), id, cancellationToken);

        return result is not null ? TypedResults.Ok(result)
            : error is null or MockExamError.NotFound ? TypedResults.NotFound()
            : ToProblem(error.Value);
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> SetChoiceAsync(
        Guid id,
        int position,
        SetMockExamChoiceRequest request,
        ClaimsPrincipal user,
        MockExamService mockExams,
        CancellationToken cancellationToken) =>
        ToResult(await mockExams.SetChoiceAsync(user.GetUserId(), id, position, request.Choice, cancellationToken));

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> ClearChoiceAsync(
        Guid id,
        int position,
        ClaimsPrincipal user,
        MockExamService mockExams,
        CancellationToken cancellationToken) =>
        ToResult(await mockExams.SetChoiceAsync(user.GetUserId(), id, position, choice: null, cancellationToken));

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> SubmitAsync(
        Guid id,
        ClaimsPrincipal user,
        MockExamService mockExams,
        CancellationToken cancellationToken) =>
        ToResult(await mockExams.SubmitAsync(user.GetUserId(), id, cancellationToken));

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> DiscardAsync(
        Guid id,
        ClaimsPrincipal user,
        MockExamService mockExams,
        CancellationToken cancellationToken) =>
        ToResult(await mockExams.DiscardAsync(user.GetUserId(), id, cancellationToken));

    private static Results<NoContent, NotFound, ProblemHttpResult> ToResult(MockExamError? error) => error switch
    {
        null => TypedResults.NoContent(),
        MockExamError.NotFound => TypedResults.NotFound(),
        { } other => ToProblem(other),
    };

    private static ProblemHttpResult ToProblem(MockExamError error) => error switch
    {
        MockExamError.InvalidChoice => Problem("Escolha uma das opções da questão.", StatusCodes.Status400BadRequest),
        MockExamError.InvalidSize => Problem("Escolha um dos tamanhos oferecidos.", StatusCodes.Status400BadRequest),
        MockExamError.ExamNoticeRequired => Problem("Escolha um edital antes de fazer um simulado."),
        MockExamError.AlreadyOpen => Problem("Você já tem um simulado aberto."),
        MockExamError.NotSubmitted => Problem("Entregue o simulado para ver o resultado."),
        _ => Problem("Este simulado já terminou."),
    };

    private static ProblemHttpResult Problem(string detail, int statusCode = StatusCodes.Status409Conflict) =>
        TypedResults.Problem(detail, statusCode: statusCode);
}

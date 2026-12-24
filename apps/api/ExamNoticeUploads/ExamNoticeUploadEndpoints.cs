using System.Net.Mime;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Passway.Api.Auth;

namespace Passway.Api.ExamNoticeUploads;

internal static class ExamNoticeUploadEndpoints
{
    public static void MapExamNoticeUploads(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/exam-notice-draft")
            .WithTags("ExamNoticeUploads")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/", UploadAsync)
            .WithName("UploadExamNotice")
            .Accepts<Stream>(MediaTypeNames.Application.Pdf)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        group.MapGet("/", GetAsync)
            .WithName("GetExamNoticeDraft")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/", DiscardAsync).WithName("DiscardExamNoticeDraft");
        group.MapPost("/analysis", AnalyzeAsync)
            .WithName("AnalyzeExamNotice")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        group.MapPost("/confirmation", ConfirmAsync)
            .WithName("ConfirmExamNotice")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Results<Ok<ExamNoticeDraftResponse>, ProblemHttpResult>> UploadAsync(
        HttpRequest request,
        ClaimsPrincipal user,
        NoticeDraftService drafts,
        IOptions<ExamNoticeUploadOptions> options,
        CancellationToken cancellationToken)
    {
        var (draft, error) = await drafts.UploadAsync(
            user.GetUserId(), request.Body, request.ContentLength, cancellationToken);
        return error is { } reason ? NoticeUploadProblems.Describe(reason, options.Value) : TypedResults.Ok(draft);
    }

    private static async Task<Results<Ok<ExamNoticeDraftResponse>, NotFound>> GetAsync(
        ClaimsPrincipal user,
        NoticeDraftService drafts,
        CancellationToken cancellationToken) =>
        await drafts.GetAsync(user.GetUserId(), cancellationToken) is { } draft
            ? TypedResults.Ok(draft)
            : TypedResults.NotFound();

    private static async Task<NoContent> DiscardAsync(
        ClaimsPrincipal user,
        NoticeDraftService drafts,
        CancellationToken cancellationToken)
    {
        await drafts.DiscardAsync(user.GetUserId(), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<ExamNoticeDraftResponse>, ProblemHttpResult>> AnalyzeAsync(
        AnalyzeExamNoticeRequest request,
        ClaimsPrincipal user,
        NoticeAnalysisService analyses,
        IOptions<ExamNoticeUploadOptions> options,
        CancellationToken cancellationToken)
    {
        var (draft, error) = await analyses.AnalyzeAsync(user.GetUserId(), request, cancellationToken);
        return error is { } reason ? NoticeUploadProblems.Describe(reason, options.Value) : TypedResults.Ok(draft);
    }

    private static async Task<Results<Created<AddedExamNoticeResponse>, ProblemHttpResult>> ConfirmAsync(
        ConfirmExamNoticeRequest request,
        ClaimsPrincipal user,
        NoticeConfirmationService confirmations,
        IOptions<ExamNoticeUploadOptions> options,
        CancellationToken cancellationToken)
    {
        var (added, error) = await confirmations.ConfirmAsync(user.GetUserId(), request, cancellationToken);
        return added is null
            ? NoticeUploadProblems.Describe(error!.Value, options.Value)
            : TypedResults.Created($"/api/exam-notices/{added.Slug}", added);
    }
}

using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Passway.Api.Auth;
using Passway.Data.Entities;

namespace Passway.Api.Radar;

internal static class RadarEndpoints
{
    public static void MapRadar(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/radar")
            .WithTags("Radar")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/", GetAsync)
            .WithName("GetRadar")
            .ProducesValidationProblem();
        group.MapPost("/searches", SearchAsync)
            .WithName("SearchContests")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        group.MapPut("/contests/{id:guid}/decision", DecideAsync)
            .WithName("DecideOnContest")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/contests/{id:guid}/decision", ForgetDecisionAsync)
            .WithName("ForgetContestDecision")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Ok<RadarResponse>> GetAsync(
        [EnumDataType(typeof(ContestRegion))] ContestRegion? region,
        [EnumDataType(typeof(ContestArea))] ContestArea? area,
        ClaimsPrincipal user,
        RadarService radar,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await radar.GetAsync(user.GetUserId(), region, area, cancellationToken));

    private static async Task<Results<Ok<RadarResponse>, ProblemHttpResult>> SearchAsync(
        SearchContestsRequest request,
        ClaimsPrincipal user,
        RadarService radar,
        IOptions<RadarOptions> options,
        CancellationToken cancellationToken)
    {
        var (response, error) = await radar.SearchAsync(
            user.GetUserId(),
            request.Region,
            request.Area,
            cancellationToken);

        return error is { } reason
            ? RadarProblems.Describe(reason, options.Value)
            : TypedResults.Ok(response);
    }

    private static async Task<Results<NoContent, NotFound>> DecideAsync(
        Guid id,
        DecideOnContestRequest request,
        ClaimsPrincipal user,
        RadarService radar,
        CancellationToken cancellationToken) =>
        await radar.DecideAsync(user.GetUserId(), id, request.Decision, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static async Task<Results<NoContent, NotFound>> ForgetDecisionAsync(
        Guid id,
        ClaimsPrincipal user,
        RadarService radar,
        CancellationToken cancellationToken) =>
        await radar.DecideAsync(user.GetUserId(), id, decision: null, cancellationToken)
            ? TypedResults.NoContent()
            : TypedResults.NotFound();
}

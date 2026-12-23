using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Passway.Api.Assistant;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.Radar;

namespace Passway.Api.Radar;

internal sealed class RadarService(
    AppDbContext db,
    ContestSearcher searcher,
    IOptions<RadarOptions> options,
    TimeProvider clock)
{
    public async Task<RadarResponse> GetAsync(
        Guid userId,
        ContestRegion? region,
        ContestArea? area,
        CancellationToken cancellationToken)
    {
        var search = await db.RadarSearches
            .AsNoTracking()
            .Where(search => search.UserId == userId
                && search.CompletedAt != null
                && (region == null || search.Region == region)
                && (area == null || search.Area == area))
            .OrderByDescending(search => search.CompletedAt)
            .FirstOrDefaultAsync(cancellationToken);
        var searchedRegion = region ?? search?.Region;
        var searchedArea = area ?? search?.Area;

        var today = clock.GetSaoPauloToday();
        var contests = await db.RadarContests
            .AsNoTracking()
            .Where(contest => contest.UserId == userId
                && (contest.Decision == ContestDecision.Interested
                    || (contest.SearchedRegion == searchedRegion
                        && contest.SearchedArea == searchedArea
                        && (contest.RegistrationEndsOn == null || contest.RegistrationEndsOn >= today))))
            .ToListAsync(cancellationToken);
        return new RadarResponse(
            searchedRegion,
            searchedArea,
            search?.CompletedAt,
            [
                .. contests
                    .OrderBy(contest => contest.RegistrationEndsOn < today)
                    .ThenBy(contest => contest.RegistrationEndsOn ?? DateOnly.MaxValue)
                    .ThenBy(contest => contest.Status)
                    .ThenBy(contest => contest.Id)
                    .Select(contest => Describe(contest, today)),
            ]);
    }

    public async Task<(RadarResponse? Response, RadarError? Error)> SearchAsync(
        Guid userId,
        ContestRegion region,
        ContestArea area,
        CancellationToken cancellationToken)
    {
        if (await StartSearchAsync(userId, region, area, cancellationToken) is not { } search)
        {
            return (null, RadarError.DayLimit);
        }

        var (found, error) = await searcher.SearchAsync(userId, region, area, cancellationToken);
        if (found is null)
        {
            return (null, error);
        }

        await SaveAsync(search, found, cancellationToken);
        return (await GetAsync(userId, region, area, cancellationToken), null);
    }

    public async Task<bool> DecideAsync(
        Guid userId,
        Guid id,
        ContestDecision? decision,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);
        var decided = await db.RadarContests.SingleOrDefaultAsync(
            contest => contest.UserId == userId && contest.Id == id,
            cancellationToken);
        if (decided is null)
        {
            return false;
        }

        decided.Decision = decision;
        if (decision is not null)
        {
            var undecided = await db.RadarContests
                .Where(contest => contest.UserId == userId && contest.Id != id && contest.Decision == null)
                .ToListAsync(cancellationToken);
            db.RadarContests.RemoveRange(
                undecided.Where(contest => HasSameName(decided, contest.Organization, contest.Name)));
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private async Task<RadarSearch?> StartSearchAsync(
        Guid userId,
        ContestRegion region,
        ContestArea area,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);
        var now = clock.GetUtcNow();
        var dayAgo = now.AddDays(-1);
        var searchCount = await db.RadarSearches.CountAsync(
            search => search.UserId == userId && search.StartedAt > dayAgo,
            cancellationToken);
        if (searchCount >= options.Value.SearchesPerDay)
        {
            return null;
        }

        var search = new RadarSearch { UserId = userId, Region = region, Area = area, StartedAt = now };
        db.RadarSearches.Add(search);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return search;
    }

    private async Task SaveAsync(
        RadarSearch search,
        IReadOnlyList<FoundContest> found,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(search.UserId, cancellationToken);
        await db.RadarContests
            .Where(contest => contest.UserId == search.UserId
                && contest.SearchedRegion == search.Region
                && contest.SearchedArea == search.Area
                && contest.Decision == null)
            .ExecuteDeleteAsync(cancellationToken);
        var decided = await db.RadarContests
            .Where(contest => contest.UserId == search.UserId && contest.Decision != null)
            .ToListAsync(cancellationToken);
        var sameNameFirst = found
            .OrderByDescending(contest => decided.Exists(known => HasSameName(known, contest.Organization, contest.Name)))
            .ToList();
        foreach (var contest in sameNameFirst)
        {
            var match = decided.Find(known => HasSameName(known, contest.Organization, contest.Name))
                ?? decided.Find(known => HasSameDeadline(known, contest));
            if (match is not null)
            {
                Update(match, contest);
                decided.Remove(match);
            }
            else
            {
                db.RadarContests.Add(Create(search, contest));
            }
        }

        search.CompletedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static bool HasSameName(RadarContest known, string organization, string name) =>
        known.Organization.IsSameAs(organization) && known.Name.IsSameAs(name);

    private static bool HasSameDeadline(RadarContest known, FoundContest found) =>
        known.Organization.IsSameAs(found.Organization)
        && known.RegistrationEndsOn is { } endsOn
        && endsOn == found.RegistrationEndsOn;

    private static RadarContest Create(RadarSearch search, FoundContest found) => new()
    {
        UserId = search.UserId,
        SearchedRegion = search.Region,
        SearchedArea = search.Area,
        Name = found.Name,
        Organization = found.Organization,
        Region = found.Region,
        Status = found.Status,
        Board = found.Board,
        RegistrationEndsOn = found.RegistrationEndsOn,
        Vacancies = found.Vacancies,
        Salary = found.Salary,
        SourceUrl = found.SourceUrl,
    };

    private static void Update(RadarContest known, FoundContest found)
    {
        known.Name = found.Name;
        known.Region = found.Region;
        known.Status = found.Status;
        known.Board = found.Board ?? known.Board;
        known.RegistrationEndsOn = found.RegistrationEndsOn ?? known.RegistrationEndsOn;
        known.Vacancies = found.Vacancies ?? known.Vacancies;
        known.Salary = found.Salary ?? known.Salary;
        known.SourceUrl = found.SourceUrl;
    }

    private static RadarContestResponse Describe(RadarContest contest, DateOnly today) => new(
        contest.Id,
        contest.Name,
        contest.Organization,
        contest.Region,
        contest.Status,
        contest.Board,
        contest.RegistrationEndsOn,
        contest.RegistrationEndsOn < today,
        contest.Vacancies,
        contest.Salary,
        contest.SourceUrl,
        OfficialSource.IsOfficial(new Uri(contest.SourceUrl)),
        contest.Decision);
}

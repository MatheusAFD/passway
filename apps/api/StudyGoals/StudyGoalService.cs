using Microsoft.EntityFrameworkCore;
using Passway.Data;
using Passway.Data.Entities;
using Passway.Domain.StudyPlans;

namespace Passway.Api.StudyGoals;

internal sealed class StudyGoalService(AppDbContext db, TimeProvider clock)
{
    public const int MaxYearsUntilExam = 5;

    public async Task<IReadOnlyList<StudyGoalResponse>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var notices = await db.GetStudiedNoticesAsync(userId, clock.GetSaoPauloToday(), cancellationToken);

        return
        [
            .. notices.Select(notice => new StudyGoalResponse(
                notice.Slug,
                notice.Name,
                notice.ExamDate,
                notice.HasOwnExamDate,
                notice.HasExamPassed,
                notice.Priority)),
        ];
    }

    public async Task<(StudyGoalResponse? Goal, StudyGoalError? Error)> SaveAsync(
        Guid userId,
        string slug,
        DateOnly? examDate,
        StudyPriority priority,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        if (await SaveInTransactionAsync(userId, slug, examDate, priority, cancellationToken) is { } error)
        {
            return (null, error);
        }

        var goal = await GetAsync(userId, slug, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (goal, null);
    }

    public async Task<(StudyGoalResponse? Goal, StudyGoalError? Error)> SaveOrReplaceAllAsync(
        Guid userId,
        string slug,
        DateOnly? examDate,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);

        var goals = db.StudyGoals.Where(goal => goal.UserId == userId);
        var savedPriority = await goals
            .Where(goal => goal.ExamNotice.Slug == slug)
            .Select(goal => (StudyPriority?)goal.Priority)
            .SingleOrDefaultAsync(cancellationToken);
        if (savedPriority is null)
        {
            await goals.ExecuteDeleteAsync(cancellationToken);
        }

        var priority = savedPriority ?? StudyPriority.Normal;
        if (await SaveInTransactionAsync(userId, slug, examDate, priority, cancellationToken) is { } error)
        {
            return (null, error);
        }

        var goal = await GetAsync(userId, slug, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (goal, null);
    }

    public async Task<bool> RemoveAsync(Guid userId, string slug, CancellationToken cancellationToken)
    {
        await using var transaction = await db.BeginUserTransactionAsync(userId, cancellationToken);
        var removedGoals = await db.StudyGoals
            .Where(goal => goal.UserId == userId && goal.ExamNotice.Slug == slug)
            .ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return removedGoals > 0;
    }

    public async Task<StudyGoalError?> SaveInTransactionAsync(
        Guid userId,
        string slug,
        DateOnly? examDate,
        StudyPriority priority,
        CancellationToken cancellationToken)
    {
        if (FindDateError(examDate) is { } dateError)
        {
            return dateError;
        }

        var notice = await db.ExamNotices
            .VisibleTo(userId)
            .SingleOrDefaultAsync(notice => notice.Slug == slug, cancellationToken);
        if (notice is null)
        {
            return StudyGoalError.NotFound;
        }

        var goals = await db.StudyGoals.Where(goal => goal.UserId == userId).ToListAsync(cancellationToken);
        var goal = goals.Find(goal => goal.ExamNoticeId == notice.Id);
        if (goal is null)
        {
            if (goals.Count >= StudyGoalRules.MaxGoals)
            {
                return StudyGoalError.LimitReached;
            }

            goal = new StudyGoal
            {
                User = await db.Users.SingleAsync(user => user.Id == userId, cancellationToken),
                ExamNotice = notice,
                UpdatedAt = clock.GetUtcNow(),
            };
            db.StudyGoals.Add(goal);
        }

        goal.ExamDate = examDate;
        goal.Priority = priority;
        goal.UpdatedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }

    private StudyGoalError? FindDateError(DateOnly? examDate)
    {
        var today = clock.GetSaoPauloToday();
        if (examDate < today)
        {
            return StudyGoalError.ExamDatePassed;
        }

        return examDate > today.AddYears(MaxYearsUntilExam) ? StudyGoalError.ExamDateTooFar : null;
    }

    private async Task<StudyGoalResponse> GetAsync(Guid userId, string slug, CancellationToken cancellationToken)
    {
        var goals = await ListAsync(userId, cancellationToken);
        return goals.Single(goal => goal.ExamNoticeSlug == slug);
    }
}

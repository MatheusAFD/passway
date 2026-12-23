using Microsoft.AspNetCore.Mvc;

namespace Passway.Api.StudyPlans;

internal sealed class StudyPlanProblemDetails : ProblemDetails
{
    public required StudyPlanError Reason { get; init; }
}

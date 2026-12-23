using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class StudyRoutineTests
{
    private static readonly DateOnly Monday = new(2027, 3, 1);

    [TestMethod]
    public void DaysOff_HasOnlyWholeDatesAndEachOnce()
    {
        var routine = new StudyRoutine(
            Availability: [],
            [
                new(DayOfWeek.Friday, Date: null, Start: null, End: null),
                new(DayOfWeek: null, Monday.AddDays(1), new TimeOnly(8, 0), new TimeOnly(9, 0)),
                new(DayOfWeek: null, Monday, Start: null, End: null),
                new(DayOfWeek: null, Monday, Start: null, End: null),
            ]);

        Assert.AreEqual(Monday, Assert.ContainsSingle(routine.DaysOff));
        Assert.IsTrue(routine.IsDayOff(Monday));
        Assert.IsFalse(routine.IsDayOff(Monday.AddDays(1)));
        Assert.IsFalse(routine.IsDayOff(Monday.AddDays(4)));
    }

    [TestMethod]
    public void WithoutDays_TurnsThemIntoDaysOff() =>
        Assert.IsTrue(new StudyRoutine([], []).WithoutDays([Monday]).IsDayOff(Monday));
}

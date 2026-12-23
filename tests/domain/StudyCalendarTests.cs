using System.Globalization;
using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class StudyCalendarTests
{
    private static readonly DateOnly Monday = new(2027, 3, 1);
    private static readonly DateOnly NextMonday = Monday.AddDays(7);
    private static readonly DateTime StartOfWeek = Monday.ToDateTime(TimeOnly.MinValue);

    [TestMethod]
    public void GetSessionSlots_BlockedDays_HaveNoSession()
    {
        var routine = Routine(
            [On(DayOfWeek.Tuesday, "08:00-08:50"), On(DayOfWeek.Wednesday, "08:00-08:50"), On(DayOfWeek.Friday, "08:00-08:50")]);

        var slots = StudyCalendar.GetSessionSlots(
            routine.WithoutDays([Monday.AddDays(1), Monday.AddDays(4)]), StartOfWeek, NextMonday, []);

        Assert.AreEqual(Monday.AddDays(2), Assert.ContainsSingle(slots).Date);
    }

    [TestMethod]
    [DataRow("19:00-20:30", "19:00-19:50 20:00-20:30")]
    [DataRow("14:00-14:49", "14:00-14:49")]
    [DataRow("14:00-15:24", "14:00-14:50")]
    [DataRow("14:00-15:25", "14:00-14:50 15:00-15:25")]
    [DataRow("23:00-23:59", "23:00-23:50")]
    [DataRow("23:10-23:59", "23:10-23:59")]
    public void GetSessionSlots_OneAvailability_SplitsWithBreaks(string available, string expected)
    {
        var routine = Routine([On(DayOfWeek.Wednesday, available)]);

        var slots = StudyCalendar.GetSessionSlots(routine, StartOfWeek, NextMonday, []);

        Assert.AreEqual(expected, Format(slots));
        Assert.IsTrue(slots.All(slot => slot.Date == new DateOnly(2027, 3, 3)));
    }

    [TestMethod]
    [DataRow("14:00-16:00", "13:00-14:00 16:00-18:00")]
    [DataRow("12:00-14:00", "14:00-18:00")]
    [DataRow("17:00-19:00", "13:00-17:00")]
    [DataRow("13:00-18:00", "")]
    [DataRow("08:00-13:00", "13:00-18:00")]
    [DataRow("14:00-16:00 15:00-17:00", "13:00-14:00 17:00-18:00")]
    public void GetFreeTime_WeeklyRestrictions_AreRemoved(string restricted, string expected)
    {
        var routine = Routine(
            [On(DayOfWeek.Thursday, "13:00-18:00")],
            [.. restricted.Split(' ').Select(range => Weekly(DayOfWeek.Thursday, range))]);

        Assert.AreEqual(expected, Format(StudyCalendar.GetFreeTime(routine, StartOfWeek, NextMonday)));
    }

    [TestMethod]
    public void GetFreeTime_RestrictionOnAnotherDay_ChangesNothing()
    {
        var routine = Routine(
            [On(DayOfWeek.Thursday, "13:00-18:00")],
            [Weekly(DayOfWeek.Friday, "13:00-18:00")]);

        Assert.AreEqual("13:00-18:00", Format(StudyCalendar.GetFreeTime(routine, StartOfWeek, NextMonday)));
    }

    [TestMethod]
    public void GetFreeTime_WholeDayRestrictionOnADate_RemovesOnlyThatDate()
    {
        var routine = Routine(
            [On(DayOfWeek.Thursday, "13:00-18:00")],
            [new TimeRestriction(DayOfWeek: null, new DateOnly(2027, 3, 4), Start: null, End: null)]);

        var free = StudyCalendar.GetFreeTime(routine, StartOfWeek, Monday.AddDays(14));

        Assert.AreEqual(new DateOnly(2027, 3, 11), Assert.ContainsSingle(free).Date);
    }

    [TestMethod]
    public void GetFreeTime_TwoAvailabilitiesInADay_AreOrderedAndJoinedWhenTheyTouch()
    {
        var routine = Routine(
        [
            On(DayOfWeek.Monday, "20:00-21:00"),
            On(DayOfWeek.Monday, "09:00-10:00"),
            On(DayOfWeek.Monday, "08:00-09:00"),
        ]);

        Assert.AreEqual(
            "08:00-10:00 20:00-21:00",
            Format(StudyCalendar.GetFreeTime(routine, StartOfWeek, NextMonday)));
    }

    [TestMethod]
    [DataRow("18:00:00", "19:00-20:30")]
    [DataRow("19:10:00", "19:10-20:30")]
    [DataRow("19:10:01", "19:15-20:30")]
    [DataRow("20:30:00", "")]
    [DataRow("23:58:00", "")]
    public void GetFreeTime_StartingToday_KeepsOnlyWhatIsAhead(string now, string expected)
    {
        var routine = Routine([On(DayOfWeek.Monday, "19:00-20:30")]);
        var from = Monday.ToDateTime(TimeOnly.Parse(now, CultureInfo.InvariantCulture));

        Assert.AreEqual(expected, Format(StudyCalendar.GetFreeTime(routine, from, NextMonday)));
    }

    [TestMethod]
    public void GetFreeTime_LastDate_IsExcluded()
    {
        var routine = Routine([On(DayOfWeek.Monday, "19:00-20:00"), On(DayOfWeek.Tuesday, "19:00-20:00")]);

        var free = StudyCalendar.GetFreeTime(routine, StartOfWeek, Monday.AddDays(1));

        Assert.AreEqual(Monday, Assert.ContainsSingle(free).Date);
    }

    [TestMethod]
    public void GetSessionSlots_BusyTime_IsNotReusedAndKeepsItsBreak()
    {
        var routine = Routine([On(DayOfWeek.Monday, "14:00-17:00")]);
        var busy = new StudySlot(Monday, new TimeOnly(14, 0), new TimeOnly(14, 50));

        var slots = StudyCalendar.GetSessionSlots(routine, StartOfWeek, NextMonday, [busy]);

        Assert.AreEqual("15:00-15:50 16:00-16:50", Format(slots));
    }

    private static StudyRoutine Routine(
        IReadOnlyList<AvailableTime> availability,
        IReadOnlyList<TimeRestriction>? restrictions = null) => new(availability, restrictions ?? []);

    private static AvailableTime On(DayOfWeek day, string range) => new(day, Start(range), End(range));

    private static TimeRestriction Weekly(DayOfWeek day, string range) =>
        new(day, Date: null, Start(range), End(range));

    private static TimeOnly Start(string range) => TimeOnly.Parse(range.Split('-')[0], CultureInfo.InvariantCulture);

    private static TimeOnly End(string range) => TimeOnly.Parse(range.Split('-')[1], CultureInfo.InvariantCulture);

    private static string Format(IReadOnlyList<StudySlot> slots) => string.Join(' ', slots.Select(slot =>
        string.Create(CultureInfo.InvariantCulture, $"{slot.Start:HH:mm}-{slot.End:HH:mm}")));
}

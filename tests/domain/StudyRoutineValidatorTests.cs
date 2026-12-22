using Passway.Domain.StudyPlans;

namespace Passway.Domain.Tests;

[TestClass]
public sealed class StudyRoutineValidatorTests
{
    private static readonly AvailableTime Evening = new(DayOfWeek.Monday, new(19, 0), new(20, 0));

    [TestMethod]
    public void Validate_CommonRoutine_HasNoErrors()
    {
        var routine = new StudyRoutine(
            [Evening, new(DayOfWeek.Monday, new(20, 0), new(20, 25)), new(DayOfWeek.Tuesday, new(19, 0), new(20, 0))],
            [
                new(DayOfWeek.Monday, Date: null, new(19, 0), new(19, 30)),
                new(DayOfWeek.Monday, Date: null, new(19, 10), new(19, 40)),
                new(DayOfWeek: null, new DateOnly(2027, 3, 4), Start: null, End: null),
            ]);

        Assert.IsEmpty(StudyRoutineValidator.Validate(routine));
    }

    [TestMethod]
    [DataRow(20, 0, 19, 0, "O fim precisa ser depois do início.")]
    [DataRow(19, 0, 19, 0, "O fim precisa ser depois do início.")]
    [DataRow(19, 0, 19, 24, "Cada horário livre precisa ter ao menos 25 minutos.")]
    public void Validate_InvalidAvailability_ReturnsError(
        int startHour, int startMinute, int endHour, int endMinute, string expected)
    {
        var routine = new StudyRoutine(
            [new(DayOfWeek.Monday, new(startHour, startMinute), new(endHour, endMinute))], []);

        Assert.AreEqual(expected, Assert.ContainsSingle(StudyRoutineValidator.Validate(routine)));
    }

    [TestMethod]
    public void Validate_OverlappingAvailability_ReturnsError()
    {
        var routine = new StudyRoutine([Evening, new(DayOfWeek.Monday, new(19, 30), new(21, 0))], []);

        Assert.AreEqual(
            "Dois horários livres do mesmo dia não podem se cruzar.",
            Assert.ContainsSingle(StudyRoutineValidator.Validate(routine)));
    }

    [TestMethod]
    public void Validate_LongAvailabilityCoveringTwoOthers_ReturnsError()
    {
        var routine = new StudyRoutine(
            [
                new(DayOfWeek.Monday, new(8, 0), new(18, 0)),
                new(DayOfWeek.Monday, new(9, 0), new(10, 0)),
                new(DayOfWeek.Monday, new(11, 0), new(12, 0)),
            ],
            []);

        Assert.ContainsSingle(StudyRoutineValidator.Validate(routine));
    }

    [TestMethod]
    [DynamicData(nameof(InvalidRestrictions))]
    public void Validate_InvalidRestriction_ReturnsError(TimeRestriction restriction, string expected)
    {
        var routine = new StudyRoutine([Evening], [restriction]);

        Assert.AreEqual(expected, Assert.ContainsSingle(StudyRoutineValidator.Validate(routine)));
    }

    public static IEnumerable<(TimeRestriction Restriction, string Expected)> InvalidRestrictions =>
    [
        (
            new(DayOfWeek: null, Date: null, Start: null, End: null),
            "Cada restrição precisa de um dia da semana ou de uma data."),
        (
            new(DayOfWeek.Monday, new(2027, 3, 1), Start: null, End: null),
            "Cada restrição precisa de um dia da semana ou de uma data."),
        (
            new(DayOfWeek.Monday, Date: null, new(8, 0), End: null),
            "Informe o início e o fim da restrição, ou deixe o dia todo."),
        (
            new(DayOfWeek.Monday, Date: null, Start: null, new(8, 0)),
            "Informe o início e o fim da restrição, ou deixe o dia todo."),
        (new(DayOfWeek.Monday, Date: null, new(9, 0), new(8, 0)), "O fim precisa ser depois do início."),
    ];

    [TestMethod]
    public void Validate_TooManyEntries_ReturnsError()
    {
        var restriction = new TimeRestriction(DayOfWeek.Monday, Date: null, Start: null, End: null);
        var routine = new StudyRoutine([Evening], [.. Enumerable.Repeat(restriction, 51)]);

        Assert.AreEqual(
            "A rotina aceita até 50 horários e 50 restrições.",
            Assert.ContainsSingle(StudyRoutineValidator.Validate(routine)));
    }
}

namespace Passway.Domain.MockExams;

public static class MockExamPace
{
    /// <summary>Gives a smaller exam the same time per question as the real one.</summary>
    public static int GetMinutes(int size, int examMinutes, int examQuestions) =>
        (int)Math.Ceiling((decimal)size * examMinutes / examQuestions);
}

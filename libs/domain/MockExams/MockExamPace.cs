namespace Passway.Domain.MockExams;

public static class MockExamPace
{
    public static int GetMinutes(int size, int examMinutes, int examQuestions) =>
        (int)Math.Ceiling((decimal)size * examMinutes / examQuestions);
}

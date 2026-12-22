namespace Passway.Domain.StudyPlans;

public readonly record struct SessionSplit(int ReadingMinutes, int QuestionCount)
{
    private const int MinutesPerQuestion = 2;

    private const int PracticePercent = 40;

    public static SessionSplit For(int minutes, int availableQuestions)
    {
        var questionCount = Math.Min(minutes * PracticePercent / 100 / MinutesPerQuestion, availableQuestions);
        return new(minutes - (questionCount * MinutesPerQuestion), questionCount);
    }
}

namespace Passway.Domain.Exams;

public static class QuestionChoices
{
    public const string True = "C";

    public const string False = "E";

    public static IReadOnlyList<string> For(QuestionType type, IReadOnlyList<string> optionLetters) =>
        type == QuestionType.TrueFalse ? [True, False] : optionLetters;
}

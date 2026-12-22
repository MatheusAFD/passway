namespace Passway.Api.Tutor;

public enum TutorFailure
{
    Interrupted,
    Declined,
}

public sealed class TutorModelException(TutorFailure failure) : Exception($"The tutor stopped: {failure}.")
{
    public TutorFailure Failure => failure;
}

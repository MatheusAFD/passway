namespace Passway.Api.Tutor;

public enum TutorFailure
{
    Interrupted,
    Declined,
    AccountNotChosen,
    AccountNotConnected,
    UsageLimit,
    WebSearchUnavailable,
}

public sealed class TutorModelException(TutorFailure failure) : Exception($"The tutor stopped: {failure}.")
{
    public TutorFailure Failure => failure;
}

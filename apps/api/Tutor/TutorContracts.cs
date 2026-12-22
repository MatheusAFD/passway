using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Passway.Api.Validation;

namespace Passway.Api.Tutor;

public sealed record AskTutorRequest(
    [Required, StringLength(AskTutorRequest.MaxMessageLength), NoControlCharacters] string Message)
{
    public const int MaxMessageLength = 1000;
}

internal sealed record TutorTurnResponse(Guid Id, string Message, string Reply);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TutorDelta), "delta")]
[JsonDerivedType(typeof(TutorDone), "done")]
[JsonDerivedType(typeof(TutorFailed), "failed")]
internal abstract record TutorEvent;

internal sealed record TutorDelta(string Text) : TutorEvent;

internal sealed record TutorDone(Guid TurnId) : TutorEvent;

internal sealed record TutorFailed(string Message) : TutorEvent;

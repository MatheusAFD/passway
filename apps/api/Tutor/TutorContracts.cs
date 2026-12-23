using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Passway.Api.Validation;
using Passway.Data.Entities;

namespace Passway.Api.Tutor;

public sealed record AskTutorRequest(
    [Required, StringLength(AskTutorRequest.MaxMessageLength), NoControlCharacters] string Message)
{
    public const int MaxMessageLength = 1000;
}

internal sealed record TutorTurnResponse(
    Guid Id,
    string Message,
    string Reply,
    IReadOnlyList<TutorSource> Sources);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(TutorDelta), "delta")]
[JsonDerivedType(typeof(TutorSourceUsed), "source")]
[JsonDerivedType(typeof(TutorProposal), "proposal")]
[JsonDerivedType(typeof(TutorDone), "done")]
[JsonDerivedType(typeof(TutorFailed), "failed")]
internal abstract record TutorEvent;

internal sealed record TutorDelta(string Text) : TutorEvent;

internal sealed record TutorSourceUsed(TutorSource Source) : TutorEvent;

internal sealed record TutorProposal(
    TutorProposalKind Kind,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateOnly? Date = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? TopicSlug = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? TopicName = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Minutes = null) : TutorEvent;

internal sealed record TutorDone(Guid TurnId) : TutorEvent;

internal sealed record TutorFailed(string Message) : TutorEvent;

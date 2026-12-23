using System.Collections.Concurrent;

namespace Passway.Api.Tutor;

public sealed class TutorProposals
{
    private readonly ConcurrentQueue<TutorProposal> _prepared = new();

    internal IReadOnlyList<TutorProposal> Prepared => [.. _prepared.Distinct()];

    internal void Add(TutorProposal proposal) => _prepared.Enqueue(proposal);
}

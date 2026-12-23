namespace Passway.Domain.StudyPlans;

public sealed record SessionQuestions(IReadOnlyList<Guid> Ids, int OutsideTopicCount)
{
    private enum Source
    {
        SessionTopic,
        Mistakes,
        SameSubject,
        Unrelated,
    }

    public static SessionQuestions Choose(
        int minutes,
        SessionTopic? topic,
        IReadOnlyList<SessionQuestion> available)
    {
        var candidates = available
            .Select(question => (Question: question, Source: FindSource(question, topic)))
            .Where(candidate => candidate.Source != Source.Unrelated)
            .OrderBy(candidate => candidate.Source)
            .ThenBy(candidate => candidate.Question.State)
            .ToList();
        var chosen = candidates.Take(SessionSplit.For(minutes, candidates.Count).QuestionCount).ToList();

        return new SessionQuestions(
            [.. chosen.Select(candidate => candidate.Question.Id)],
            topic is null ? 0 : chosen.Count(candidate => candidate.Source != Source.SessionTopic));
    }

    private static Source FindSource(SessionQuestion question, SessionTopic? topic)
    {
        if (question.Topic.Id == topic?.Id)
        {
            return Source.SessionTopic;
        }

        if (question.State == QuestionState.Wrong)
        {
            return Source.Mistakes;
        }

        return question.Topic.SubjectId == topic?.SubjectId ? Source.SameSubject : Source.Unrelated;
    }
}

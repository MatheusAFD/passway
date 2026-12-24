using Passway.Data.Entities;
using Passway.Domain.ExamNotices;

namespace Passway.Api.ExamNoticeUploads;

internal sealed class ExamNoticeBuilder(
    Guid ownerId,
    NoticeReview review,
    IReadOnlyDictionary<string, Topic> knownTopics,
    List<Subject> subjects,
    IReadOnlyList<string> boards)
{
    private static readonly char[] WordSeparators = [' ', '-', '/', '(', ')', ',', '.'];

    private readonly Dictionary<(Guid SubjectId, string Name), Topic> _newTopics = [];

    private readonly Dictionary<(Guid TopicId, Guid KnownTopicId), TopicSimilarity> _similarities = [];

    public IEnumerable<TopicSimilarity> Similarities => _similarities.Values;

    public ExamNotice Build(ConfirmExamNoticeRequest request)
    {
        var rules = request.Rules;
        var confirmed = request.Subjects.ToDictionary(subject => subject.Id);
        var withContent = review.Subjects
            .Where(subject => confirmed[subject.Id].Items.Any(item => !item.IsNotContent));
        return new ExamNotice
        {
            OwnerId = ownerId,
            ReviewId = review.Id,
            Slug = ContentSlug.Create(rules.Name),
            Name = rules.Name.Trim(),
            Organization = rules.Organization.Trim(),
            Board = GetBoard(rules.Board.Trim()),
            Year = rules.Year,
            ExamDate = rules.ExamDate,
            ExamDurationMinutes = rules.DurationMinutes,
            OfficialExamDurationMinutes = rules.OfficialDurationMinutes,
            WrongAnswerPenalty = rules.WrongAnswerPenalty,
            MinimumScore = rules.MinimumScore,
            Subjects = [.. withContent.Select((subject, index) => BuildSubject(subject, confirmed[subject.Id], index + 1))],
        };
    }

    private string GetBoard(string board)
    {
        var words = GetWords(board);
        return boards.FirstOrDefault(known => words.Contains(GetWords(known), StringComparison.Ordinal)) ?? board;
    }

    private static string GetWords(string name) =>
        $" {string.Join(' ', NoticeAnswerChecker.GetNameKey(name).Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries))} ";

    private ExamNoticeSubject BuildSubject(
        NoticeReviewSubjectResponse reviewed,
        ConfirmedSubjectRequest confirmed,
        int position)
    {
        var subject = GetSubject(reviewed);
        var answers = confirmed.Items.ToDictionary(item => item.Id);
        var items = reviewed.Items.Where(item => !answers[item.Id].IsNotContent);
        return new ExamNoticeSubject
        {
            Subject = subject,
            Name = reviewed.Name,
            Position = position,
            Weight = confirmed.Weight,
            QuestionCount = confirmed.QuestionCount,
            IsQuestionCountEstimated = confirmed.IsQuestionCountEstimated,
            Items =
            [
                .. items.Select((item, index) => new ExamNoticeItem
                {
                    Position = index + 1,
                    Text = item.Text,
                    Topics = [.. answers[item.Id].Topics.Select(topic => GetTopic(subject, item, topic)).Distinct()],
                }),
            ],
        };
    }

    private Subject GetSubject(NoticeReviewSubjectResponse reviewed)
    {
        var slug = review.SubjectSlugs.GetValueOrDefault(reviewed.Id);
        var name = NoticeAnswerChecker.GetNameKey(reviewed.Name);
        var known = subjects.Find(subject => subject.Slug == slug)
            ?? subjects.Find(subject => NoticeAnswerChecker.GetNameKey(subject.Name) == name);
        if (known is not null)
        {
            return known;
        }

        var added = new Subject { OwnerId = ownerId, Slug = ContentSlug.Create(reviewed.Name), Name = reviewed.Name };
        subjects.Add(added);
        return added;
    }

    private Topic GetTopic(Subject subject, NoticeReviewItemResponse item, ConfirmedTopicRequest confirmed)
    {
        if (confirmed.Match == TopicMatchKind.Same)
        {
            return knownTopics[confirmed.Slug!];
        }

        var topic = GetNewTopic(subject, confirmed.Name!.Trim());
        if (confirmed.Match == TopicMatchKind.Similar)
        {
            var known = knownTopics[confirmed.Slug!];
            var match = item.Topics.First(
                match => match.Match == TopicMatchKind.Similar && match.Slug == confirmed.Slug);
            _similarities.TryAdd(
                (topic.Id, known.Id),
                new TopicSimilarity { Topic = topic, KnownTopic = known, Difference = match.Difference! });
        }

        return topic;
    }

    private Topic GetNewTopic(Subject subject, string name)
    {
        var key = (subject.Id, NoticeAnswerChecker.GetNameKey(name));
        if (!_newTopics.TryGetValue(key, out var topic))
        {
            topic = new Topic { OwnerId = ownerId, Subject = subject, Slug = ContentSlug.Create(name), Name = name };
            _newTopics.Add(key, topic);
        }

        return topic;
    }
}

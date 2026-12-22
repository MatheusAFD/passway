namespace Passway.Domain.Import;

public static class ExamNoticeFileValidator
{
    public static IReadOnlyList<string> Validate(ExamNoticeFile file, IReadOnlyList<CatalogSubject> catalog)
    {
        var subjects = catalog.Select(subject => subject.Slug).ToHashSet();
        var topics = catalog.SelectMany(subject => subject.Topics).Select(topic => topic.Slug).ToHashSet();

        return [.. file.Subjects
            .SelectMany(subject => ValidateSubject(subject, subjects, topics))
            .Select(error => $"{file.Slug}: {error}")];
    }

    private static IEnumerable<string> ValidateSubject(
        ExamNoticeSubjectFile subject,
        HashSet<string> knownSubjects,
        HashSet<string> knownTopics)
    {
        if (!knownSubjects.Contains(subject.Subject))
        {
            yield return $"matéria \"{subject.Subject}\" não existe no catálogo";
        }

        if (subject.Weight <= 0)
        {
            yield return $"peso de \"{subject.Name}\" deve ser maior que zero";
        }

        if (subject.QuestionCount < 0)
        {
            yield return $"número de questões de \"{subject.Name}\" não pode ser negativo";
        }

        foreach (var item in subject.Items)
        {
            if (item.Topics.Count == 0)
            {
                yield return $"tópico \"{item.Text}\" precisa de ao menos um assunto";
            }

            foreach (var topic in item.Topics.Where(topic => !knownTopics.Contains(topic)))
            {
                yield return $"assunto \"{topic}\" não existe no catálogo";
            }
        }
    }
}

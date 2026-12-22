namespace Passway.Domain.Import;

public static class ExamNoticeFileValidator
{
    public static IReadOnlyList<string> Validate(
        ExamNoticeFile file,
        IReadOnlyList<CatalogSubject> catalog,
        IReadOnlySet<string> exams)
    {
        var subjects = catalog.Select(subject => subject.Slug).ToHashSet();
        var topics = catalog.SelectMany(subject => subject.Topics).Select(topic => topic.Slug).ToHashSet();

        return [.. file.Subjects
            .SelectMany(subject => ValidateSubject(subject, subjects, topics))
            .Concat(ValidateExam(file, exams))
            .Select(error => $"{file.Slug}: {error}")];
    }

    private static IEnumerable<string> ValidateExam(ExamNoticeFile file, IReadOnlySet<string> knownExams)
    {
        if (file.Subjects.Sum(subject => subject.QuestionCount) == 0)
        {
            yield return "a prova não tem questões";
        }

        if (file.Exam.DurationMinutes <= 0)
        {
            yield return "duração da prova deve ser maior que zero";
        }

        if (file.Exam.WrongAnswerPenalty < 0)
        {
            yield return "desconto por erro não pode ser negativo";
        }

        foreach (var part in file.Exam.Parts.Where(part => part.PointsPerQuestion <= 0))
        {
            yield return $"pontos por questão de \"{part.Name}\" devem ser maiores que zero";
        }

        foreach (var exam in file.Exam.Parts.Select(part => part.Exam).Where(exam => !knownExams.Contains(exam)))
        {
            yield return $"prova \"{exam}\" não existe";
        }

        foreach (var partsOfExam in file.Exam.Parts.GroupBy(part => part.Exam).Where(parts => parts.Count() > 1))
        {
            yield return $"prova \"{partsOfExam.Key}\" aparece em mais de uma parte";
        }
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

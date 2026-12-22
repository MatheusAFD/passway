using Passway.Domain.Import;

namespace Passway.Domain.Exams;

public static class ExamFileValidator
{
    public static IReadOnlyList<string> Validate(ExamFile file, IReadOnlyList<CatalogSubject> catalog)
    {
        var topics = catalog.SelectMany(subject => subject.Topics).Select(topic => topic.Slug).ToHashSet();
        var passages = file.Passages.Select(passage => passage.Key).ToHashSet();

        return [.. ValidateMetadata(file)
            .Concat(ValidateNumbers(file.Questions))
            .Concat(file.Questions.SelectMany(question => ValidateQuestion(question, topics, passages)
                .Select(error => $"questão {question.Number} {error}")))
            .Select(error => $"{file.Slug}: {error}")];
    }

    private static IEnumerable<string> ValidateMetadata(ExamFile file)
    {
        (string Value, string Name)[] required =
        [
            (file.Slug, "o identificador"),
            (file.Board, "a banca"),
            (file.Organization, "o órgão"),
            (file.Position, "o cargo"),
            (file.SourceUrl, "o endereço da fonte"),
        ];
        foreach (var (_, name) in required.Where(field => string.IsNullOrWhiteSpace(field.Value)))
        {
            yield return $"falta {name}";
        }

        if (file.Year <= 0)
        {
            yield return "falta o ano";
        }

        foreach (var key in Repeated(file.Passages.Select(passage => passage.Key)))
        {
            yield return $"texto \"{key}\" aparece mais de uma vez";
        }
    }

    private static IEnumerable<string> ValidateNumbers(IReadOnlyList<QuestionFile> questions)
    {
        if (questions.Count == 0)
        {
            yield return "não tem questões";
            yield break;
        }

        var numbers = questions.Select(question => question.Number).ToHashSet();
        foreach (var number in Repeated(questions.Select(question => question.Number)))
        {
            yield return $"questão {number} aparece mais de uma vez";
        }

        foreach (var number in Enumerable.Range(numbers.Min(), numbers.Max() - numbers.Min() + 1).Except(numbers))
        {
            yield return $"falta a questão {number}";
        }
    }

    private static IEnumerable<string> ValidateQuestion(
        QuestionFile question,
        HashSet<string> knownTopics,
        HashSet<string> knownPassages)
    {
        if (string.IsNullOrWhiteSpace(question.Statement))
        {
            yield return "está sem enunciado";
        }

        if (string.IsNullOrWhiteSpace(question.Topic))
        {
            yield return "está sem assunto";
        }
        else if (!knownTopics.Contains(question.Topic))
        {
            yield return $"usa o assunto \"{question.Topic}\", que não existe no catálogo";
        }

        if (question.Passage is not null && !knownPassages.Contains(question.Passage))
        {
            yield return $"usa o texto \"{question.Passage}\", que não existe na prova";
        }

        if (question.Type == QuestionType.MultipleChoice && question.Options.Count < 2)
        {
            yield return "precisa de ao menos duas opções";
        }

        var letters = question.Options.Select(option => option.Letter).ToArray();
        if (Repeated(letters).Any())
        {
            yield return "repete uma opção";
        }

        if (question.IsVoided)
        {
            yield break;
        }

        if (question.Answer is null)
        {
            yield return "está sem gabarito";
        }
        else if (!QuestionChoices.For(question.Type, letters).Contains(question.Answer))
        {
            yield return $"tem gabarito \"{question.Answer}\", que não é uma das opções";
        }
    }

    private static IEnumerable<T> Repeated<T>(IEnumerable<T> values) =>
        values.GroupBy(value => value).Where(group => group.Count() > 1).Select(group => group.Key);
}

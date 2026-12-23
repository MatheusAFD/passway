using Microsoft.EntityFrameworkCore;
using Passway.Data.Entities;
using Passway.Domain.Exams;

namespace Passway.Data.Import;

internal sealed class ExamWriter(AppDbContext db, Dictionary<string, Topic> topics)
{
    public async Task<Exam> SaveAsync(ExamFile file, CancellationToken cancellationToken)
    {
        var exam = await db.Exams
            .AsSplitQuery()
            .Include(exam => exam.Passages)
            .Include(exam => exam.Questions).ThenInclude(question => question.Options)
            .SingleOrDefaultAsync(exam => exam.Slug == file.Slug, cancellationToken);
        if (exam is null)
        {
            exam = new Exam
            {
                Slug = file.Slug,
                Board = file.Board,
                Organization = file.Organization,
                Position = file.Position,
                Year = file.Year,
                SourceUrl = file.SourceUrl,
            };
            db.Exams.Add(exam);
        }

        exam.Board = file.Board;
        exam.Organization = file.Organization;
        exam.Position = file.Position;
        exam.Year = file.Year;
        exam.SourceUrl = file.SourceUrl;

        await RemoveMissingQuestionsAsync(exam, file, cancellationToken);
        var passages = SavePassages(exam, file);
        foreach (var question in file.Questions)
        {
            SaveQuestion(exam, question, passages);
        }

        await db.SaveChangesAsync(cancellationToken);
        return exam;
    }

    private async Task RemoveMissingQuestionsAsync(Exam exam, ExamFile file, CancellationToken cancellationToken)
    {
        var fileNumbers = file.Questions.Select(question => question.Number).ToHashSet();
        var missing = exam.Questions.Where(question => !fileNumbers.Contains(question.Number)).ToList();
        var missingIds = missing.Select(question => question.Id).ToList();
        var answeredNumbers = await db.Questions
            .Where(question => missingIds.Contains(question.Id) && question.Answers.Count > 0)
            .OrderBy(question => question.Number)
            .Select(question => question.Number)
            .ToListAsync(cancellationToken);
        var mockExamNumbers = await db.Questions
            .Where(question => missingIds.Contains(question.Id)
                && db.Set<MockExamQuestion>().Any(drawnQuestion => drawnQuestion.QuestionId == question.Id))
            .OrderBy(question => question.Number)
            .Select(question => question.Number)
            .ToListAsync(cancellationToken);
        var sessionNumbers = await db.Questions
            .Where(question => missingIds.Contains(question.Id)
                && db.StudySessionQuestions.Any(chosenQuestion => chosenQuestion.QuestionId == question.Id))
            .OrderBy(question => question.Number)
            .Select(question => question.Number)
            .ToListAsync(cancellationToken);
        string[] errors =
        [
            .. answeredNumbers.Select(number =>
                $"{file.Slug}: questão {number} já foi respondida e não pode sair do arquivo"),
            .. mockExamNumbers.Except(answeredNumbers).Select(number =>
                $"{file.Slug}: questão {number} está em um simulado e não pode sair do arquivo"),
            .. sessionNumbers.Except(answeredNumbers).Except(mockExamNumbers).Select(number =>
                $"{file.Slug}: questão {number} está em uma sessão de estudo e não pode sair do arquivo"),
        ];
        if (errors.Length > 0)
        {
            throw new ImportValidationException(errors);
        }

        db.Questions.RemoveRange(missing);
    }

    private Dictionary<string, Passage> SavePassages(Exam exam, ExamFile file)
    {
        var existing = exam.Passages.ToDictionary(passage => passage.Key);
        var saved = new Dictionary<string, Passage>();
        foreach (var passageFile in file.Passages)
        {
            if (existing.Remove(passageFile.Key, out var passage))
            {
                passage.Text = passageFile.Text;
            }
            else
            {
                passage = new Passage { ExamId = exam.Id, Key = passageFile.Key, Text = passageFile.Text };
                db.Add(passage);
            }

            saved.Add(passageFile.Key, passage);
        }

        db.RemoveRange(existing.Values);
        return saved;
    }

    private void SaveQuestion(Exam exam, QuestionFile file, Dictionary<string, Passage> passages)
    {
        var question = exam.Questions.SingleOrDefault(question => question.Number == file.Number);
        if (question is null)
        {
            question = new Question
            {
                ExamId = exam.Id,
                Number = file.Number,
                Type = file.Type,
                Statement = file.Statement,
                Topic = topics[file.Topic],
            };
            db.Questions.Add(question);
        }

        question.Type = file.Type;
        question.Command = file.Command;
        question.Statement = file.Statement;
        question.CorrectChoice = file.Answer;
        question.IsVoided = file.IsVoided;
        question.UnusableReason = file.UnusableReason;
        question.Topic = topics[file.Topic];
        question.Passage = file.Passage is null ? null : passages[file.Passage];
        question.PassageId = question.Passage?.Id;
        SaveOptions(question, file);
    }

    private void SaveOptions(Question question, QuestionFile file)
    {
        var existing = question.Options.ToDictionary(option => option.Letter);
        foreach (var optionFile in file.Options)
        {
            if (existing.Remove(optionFile.Letter, out var option))
            {
                option.Text = optionFile.Text;
                continue;
            }

            db.Add(new QuestionOption
            {
                QuestionId = question.Id,
                Letter = optionFile.Letter,
                Text = optionFile.Text,
            });
        }

        db.RemoveRange(existing.Values);
    }
}

using Microsoft.EntityFrameworkCore;
using Passway.Data.Entities;
using Passway.Domain.Exams;
using Passway.Domain.Import;

namespace Passway.Data.Import;

public sealed class ContentImporter(AppDbContext db)
{
    public async Task<ImportSummary> ImportAsync(
        IReadOnlyList<CatalogSubject> catalog,
        IReadOnlyList<ExamNoticeFile> examNotices,
        IReadOnlyList<ExamFile> exams,
        CancellationToken cancellationToken)
    {
        var examSlugs = exams.Select(exam => exam.Slug).ToHashSet();
        string[] errors =
        [
            .. examNotices.SelectMany(examNotice => ExamNoticeFileValidator.Validate(examNotice, catalog, examSlugs)),
            .. exams.SelectMany(exam => ExamFileValidator.Validate(exam, catalog)),
            .. exams.GroupBy(exam => exam.Slug)
                .Where(group => group.Count() > 1)
                .Select(group => $"{group.Key}: aparece em mais de um arquivo"),
        ];
        if (errors.Length > 0)
        {
            throw new ImportValidationException(errors);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var subjects = await SaveSubjectsAsync(catalog, cancellationToken);
        var topics = await SaveTopicsAsync(catalog, subjects, cancellationToken);
        var examWriter = new ExamWriter(db, topics);
        var savedExams = new Dictionary<string, Exam>();
        foreach (var exam in exams)
        {
            savedExams.Add(exam.Slug, await examWriter.SaveAsync(exam, cancellationToken));
        }

        foreach (var examNotice in examNotices)
        {
            await SaveExamNoticeAsync(examNotice, subjects, topics, savedExams, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new ImportSummary(
            examNotices.Count,
            catalog.Sum(subject => subject.Topics.Count),
            exams.Sum(exam => exam.Questions.Count));
    }

    private async Task<Dictionary<string, Subject>> SaveSubjectsAsync(
        IReadOnlyList<CatalogSubject> catalog,
        CancellationToken cancellationToken)
    {
        var subjects = await db.Subjects.ToDictionaryAsync(subject => subject.Slug, cancellationToken);
        foreach (var catalogSubject in catalog)
        {
            if (subjects.TryGetValue(catalogSubject.Slug, out var existing))
            {
                existing.Name = catalogSubject.Name;
                continue;
            }

            var subject = new Subject { Slug = catalogSubject.Slug, Name = catalogSubject.Name };
            db.Subjects.Add(subject);
            subjects.Add(catalogSubject.Slug, subject);
        }

        await db.SaveChangesAsync(cancellationToken);
        return subjects;
    }

    private async Task<Dictionary<string, Topic>> SaveTopicsAsync(
        IReadOnlyList<CatalogSubject> catalog,
        Dictionary<string, Subject> subjects,
        CancellationToken cancellationToken)
    {
        var topics = await db.Topics.ToDictionaryAsync(topic => topic.Slug, cancellationToken);
        foreach (var catalogSubject in catalog)
        {
            var subject = subjects[catalogSubject.Slug];
            foreach (var catalogTopic in catalogSubject.Topics)
            {
                if (topics.TryGetValue(catalogTopic.Slug, out var existing))
                {
                    existing.Name = catalogTopic.Name;
                    existing.Subject = subject;
                    continue;
                }

                var topic = new Topic { Subject = subject, Slug = catalogTopic.Slug, Name = catalogTopic.Name };
                db.Topics.Add(topic);
                topics.Add(catalogTopic.Slug, topic);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return topics;
    }

    // Replaces the children but keeps the exam notice row, because study goals point to its id.
    private async Task SaveExamNoticeAsync(
        ExamNoticeFile file,
        Dictionary<string, Subject> subjects,
        Dictionary<string, Topic> topics,
        Dictionary<string, Exam> exams,
        CancellationToken cancellationToken)
    {
        var examNotice = await db.ExamNotices
            .SingleOrDefaultAsync(notice => notice.Slug == file.Slug, cancellationToken);
        if (examNotice is null)
        {
            examNotice = new ExamNotice
            {
                Slug = file.Slug,
                Name = file.Name,
                Organization = file.Organization,
                Board = file.Board,
                Year = file.Year,
                ExamDurationMinutes = file.Exam.DurationMinutes,
                WrongAnswerPenalty = file.Exam.WrongAnswerPenalty,
            };
            db.ExamNotices.Add(examNotice);
        }
        else
        {
            await db.Set<ExamNoticeSubject>()
                .Where(subject => subject.ExamNoticeId == examNotice.Id)
                .ExecuteDeleteAsync(cancellationToken);
            await db.Set<ExamNoticePart>()
                .Where(part => part.ExamNoticeId == examNotice.Id)
                .ExecuteDeleteAsync(cancellationToken);
        }

        examNotice.Name = file.Name;
        examNotice.Organization = file.Organization;
        examNotice.Board = file.Board;
        examNotice.Year = file.Year;
        examNotice.ExamDate = file.ExamDate;
        examNotice.ExamDurationMinutes = file.Exam.DurationMinutes;
        examNotice.OfficialExamDurationMinutes = file.Exam.OfficialDurationMinutes;
        examNotice.WrongAnswerPenalty = file.Exam.WrongAnswerPenalty;
        examNotice.MinimumScore = file.Exam.MinimumScore;
        db.AddRange(file.Exam.Parts.Select((part, index) => new ExamNoticePart
        {
            ExamNoticeId = examNotice.Id,
            Position = index + 1,
            Name = part.Name,
            Exam = exams[part.Exam],
            PointsPerQuestion = part.PointsPerQuestion,
            MinimumScore = part.MinimumScore,
        }));
        db.AddRange(file.Subjects.Select((subject, index) => new ExamNoticeSubject
        {
            ExamNoticeId = examNotice.Id,
            Subject = subjects[subject.Subject],
            Name = subject.Name,
            Position = index + 1,
            Weight = subject.Weight,
            QuestionCount = subject.QuestionCount,
            Items = [.. subject.Items.Select((item, itemIndex) => new ExamNoticeItem
            {
                Position = itemIndex + 1,
                Text = item.Text,
                Topics = [.. item.Topics.Distinct().Select(slug => topics[slug])],
            })],
        }));

        await db.SaveChangesAsync(cancellationToken);
    }
}

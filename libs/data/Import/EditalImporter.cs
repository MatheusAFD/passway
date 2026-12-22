using Microsoft.EntityFrameworkCore;
using Rumo.Data.Entities;
using Rumo.Domain.Import;

namespace Rumo.Data.Import;

public sealed class EditalImporter(AppDbContext db)
{
    public async Task<ImportSummary> ImportAsync(
        IReadOnlyList<CatalogSubject> catalog,
        IReadOnlyList<EditalFile> editais,
        CancellationToken cancellationToken)
    {
        string[] errors = [.. editais.SelectMany(edital => EditalFileValidator.Validate(edital, catalog))];
        if (errors.Length > 0)
        {
            throw new ImportValidationException(errors);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var subjects = await SaveSubjectsAsync(catalog, cancellationToken);
        var topics = await SaveTopicsAsync(catalog, subjects, cancellationToken);
        foreach (var edital in editais)
        {
            await SaveEditalAsync(edital, subjects, topics, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return new ImportSummary(editais.Count, catalog.Sum(subject => subject.Topics.Count));
    }

    private async Task<Dictionary<string, Subject>> SaveSubjectsAsync(
        IReadOnlyList<CatalogSubject> catalog,
        CancellationToken cancellationToken)
    {
        var subjects = await db.Subjects.ToDictionaryAsync(subject => subject.Slug, cancellationToken);
        foreach (var file in catalog)
        {
            if (subjects.TryGetValue(file.Slug, out var existing))
            {
                existing.Name = file.Name;
                continue;
            }

            var subject = new Subject { Slug = file.Slug, Name = file.Name };
            db.Subjects.Add(subject);
            subjects.Add(file.Slug, subject);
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
        foreach (var (subject, file) in catalog.SelectMany(s => s.Topics.Select(t => (subjects[s.Slug], t))))
        {
            if (topics.TryGetValue(file.Slug, out var existing))
            {
                existing.Name = file.Name;
                existing.Subject = subject;
                continue;
            }

            var topic = new Topic { Subject = subject, Slug = file.Slug, Name = file.Name };
            db.Topics.Add(topic);
            topics.Add(file.Slug, topic);
        }

        await db.SaveChangesAsync(cancellationToken);
        return topics;
    }

    // Replaces the children but keeps the edital row, because study goals point to its id.
    private async Task SaveEditalAsync(
        EditalFile file,
        Dictionary<string, Subject> subjects,
        Dictionary<string, Topic> topics,
        CancellationToken cancellationToken)
    {
        var edital = await db.Editais.SingleOrDefaultAsync(e => e.Slug == file.Slug, cancellationToken);
        if (edital is null)
        {
            edital = new Edital
            {
                Slug = file.Slug,
                Name = file.Name,
                Organization = file.Organization,
                Board = file.Board,
                Year = file.Year,
            };
            db.Editais.Add(edital);
        }
        else
        {
            await db.Set<EditalSubject>()
                .Where(subject => subject.EditalId == edital.Id)
                .ExecuteDeleteAsync(cancellationToken);
        }

        edital.Name = file.Name;
        edital.Organization = file.Organization;
        edital.Board = file.Board;
        edital.Year = file.Year;
        edital.ExamDate = file.ExamDate;
        db.AddRange(file.Subjects.Select((subject, index) => new EditalSubject
        {
            EditalId = edital.Id,
            Subject = subjects[subject.Subject],
            Name = subject.Name,
            Position = index + 1,
            Weight = subject.Weight,
            QuestionCount = subject.QuestionCount,
            Items = [.. subject.Items.Select((item, itemIndex) => new EditalItem
            {
                Position = itemIndex + 1,
                Text = item.Text,
                Topics = [.. item.Topics.Distinct().Select(slug => topics[slug])],
            })],
        }));

        await db.SaveChangesAsync(cancellationToken);
    }
}

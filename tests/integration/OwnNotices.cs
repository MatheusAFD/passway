using Microsoft.EntityFrameworkCore;
using Passway.Data.Entities;

namespace Passway.Integration.Tests;

internal static class OwnNotices
{
    public static async Task<string> AddOwnNoticeAsync(
        this ApiFactory api,
        string email,
        string slug,
        CancellationToken cancellationToken)
    {
        await using var db = api.CreateContext();
        var ownerId = await db.Users
            .Where(user => user.Email == email)
            .Select(user => user.Id)
            .SingleAsync(cancellationToken);
        var subject = new Subject { OwnerId = ownerId, Slug = $"{slug}-subject", Name = "Arquivologia" };
        var topic = new Topic { OwnerId = ownerId, Subject = subject, Slug = $"{slug}-topic", Name = "Protocolo" };
        db.ExamNotices.Add(new ExamNotice
        {
            OwnerId = ownerId,
            Slug = slug,
            Name = $"Edital de {email}",
            Organization = "Câmara Exemplo",
            Board = "Banca Exemplo",
            Year = 2027,
            ExamDurationMinutes = 120,
            WrongAnswerPenalty = 0,
            Subjects =
            [
                new ExamNoticeSubject
                {
                    Subject = subject,
                    Name = subject.Name,
                    Position = 1,
                    Weight = 1,
                    QuestionCount = 20,
                    IsQuestionCountEstimated = true,
                    Items = [new ExamNoticeItem { Position = 1, Text = "Protocolo.", Topics = [topic] }],
                },
            ],
        });
        await db.SaveChangesAsync(cancellationToken);
        return slug;
    }
}

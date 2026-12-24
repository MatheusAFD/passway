using Microsoft.EntityFrameworkCore;
using Passway.Data.Entities;

namespace Passway.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<LoginLink> LoginLinks => Set<LoginLink>();

    public DbSet<Subject> Subjects => Set<Subject>();

    public DbSet<Topic> Topics => Set<Topic>();

    public DbSet<ExamNotice> ExamNotices => Set<ExamNotice>();

    public DbSet<ExamNoticeDraft> ExamNoticeDrafts => Set<ExamNoticeDraft>();

    public DbSet<ExamNoticeAnalysis> ExamNoticeAnalyses => Set<ExamNoticeAnalysis>();

    public DbSet<TopicSimilarity> TopicSimilarities => Set<TopicSimilarity>();

    public DbSet<StudyGoal> StudyGoals => Set<StudyGoal>();

    public DbSet<StudyAvailability> StudyAvailabilities => Set<StudyAvailability>();

    public DbSet<StudyRestriction> StudyRestrictions => Set<StudyRestriction>();

    public DbSet<StudyWeek> StudyWeeks => Set<StudyWeek>();

    public DbSet<StudyWeekExamNotice> StudyWeekExamNotices => Set<StudyWeekExamNotice>();

    public DbSet<StudySession> StudySessions => Set<StudySession>();

    public DbSet<StudySessionQuestion> StudySessionQuestions => Set<StudySessionQuestion>();

    public DbSet<Exam> Exams => Set<Exam>();

    public DbSet<Question> Questions => Set<Question>();

    public DbSet<Answer> Answers => Set<Answer>();

    public DbSet<MockExam> MockExams => Set<MockExam>();

    public DbSet<TutorTurn> TutorTurns => Set<TutorTurn>();

    public DbSet<RadarSearch> RadarSearches => Set<RadarSearch>();

    public DbSet<RadarContest> RadarContests => Set<RadarContest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}

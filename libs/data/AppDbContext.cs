using Microsoft.EntityFrameworkCore;
using Rumo.Data.Entities;

namespace Rumo.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<LoginLink> LoginLinks => Set<LoginLink>();

    public DbSet<Subject> Subjects => Set<Subject>();

    public DbSet<Topic> Topics => Set<Topic>();

    public DbSet<ExamNotice> ExamNotices => Set<ExamNotice>();

    public DbSet<StudyGoal> StudyGoals => Set<StudyGoal>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
}

using Microsoft.EntityFrameworkCore;
using QuizApp.Api.Data.Entities;

namespace QuizApp.Api.Data;

/// <summary>
/// Entity Framework Core context for the quiz app, backed by SQLite. The model is the persistence
/// list of `agent.md` §4 — one entity per row of that table.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Quiz> Quizzes => Set<Quiz>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Option> Options => Set<Option>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Attempt> Attempts => Set<Attempt>();
    public DbSet<AnswerSubmission> AnswerSubmissions => Set<AnswerSubmission>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Quiz>()
            .Property(quiz => quiz.Title)
            .HasMaxLength(200);

        modelBuilder.Entity<User>()
            .Property(user => user.Username)
            .HasMaxLength(100);

        modelBuilder.Entity<User>()
            .Property(user => user.Email)
            .HasMaxLength(320);

        // One learner per username.
        modelBuilder.Entity<User>()
            .HasIndex(user => user.Username)
            .IsUnique();

        // One notification per attempt: a re-submitted attempt cannot queue a second email.
        modelBuilder.Entity<Notification>()
            .HasIndex(notification => notification.AttemptId)
            .IsUnique();

        modelBuilder.Entity<Notification>()
            .Property(notification => notification.Status)
            .HasConversion<string>()
            .HasMaxLength(20);
    }
}

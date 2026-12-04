using Microsoft.EntityFrameworkCore;

namespace QuizApp.Api.Data;

/// <summary>
/// Entity Framework Core context for the quiz app, backed by SQLite.
/// Add entities here as the app grows, e.g.:
/// <code>public DbSet&lt;Quiz&gt; Quizzes =&gt; Set&lt;Quiz&gt;();</code>
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);

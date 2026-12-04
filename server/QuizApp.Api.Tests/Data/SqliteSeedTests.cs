using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuizApp.Api.Data;

namespace QuizApp.Api.Tests.Data;

/// <summary>
/// The InMemory provider does not enforce the same schema rules as SQLite, so one test runs the
/// real provider against a temporary file to prove the schema and the seed work end to end.
/// </summary>
public class SqliteSeedTests : IDisposable
{
    private readonly string _databasePath = Path.Combine(
        Path.GetTempPath(),
        "opencode",
        $"quizapp-seed-{Guid.NewGuid():N}.db");

    public SqliteSeedTests()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_databasePath)!);
    }

    [Fact]
    public async Task EnsureCreated_and_the_seed_build_a_real_sqlite_database()
    {
        await using (var db = CreateContext())
        {
            Assert.True(db.Database.EnsureCreated());
            await SeedData.ApplyAsync(db);
        }

        Assert.True(File.Exists(_databasePath));

        await using var verification = CreateContext();
        Assert.Equal(2, await verification.Quizzes.CountAsync());
        Assert.Equal(10, await verification.Questions.CountAsync());
        Assert.Equal(40, await verification.Options.CountAsync());
    }

    private AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={_databasePath}")
            .Options;

        return new AppDbContext(options);
    }

    public void Dispose()
    {
        // The SQLite connection pool keeps the file open after the context is disposed.
        SqliteConnection.ClearAllPools();

        foreach (var path in new[] { _databasePath, $"{_databasePath}-wal", $"{_databasePath}-shm" })
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // Still locked on some platforms — the temp folder takes care of it.
            }
        }
    }
}

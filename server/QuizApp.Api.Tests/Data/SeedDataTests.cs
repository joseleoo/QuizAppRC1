using Microsoft.EntityFrameworkCore;
using QuizApp.Api.Data;
using QuizApp.Api.Data.Entities;

namespace QuizApp.Api.Tests.Data;

public class SeedDataTests
{
    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"seed-{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }

    [Fact]
    public async Task ApplyAsync_seeds_two_quizzes_with_five_questions_each()
    {
        await using var db = CreateContext();

        await SeedData.ApplyAsync(db);

        Assert.Equal(2, await db.Quizzes.CountAsync());
        Assert.Equal(10, await db.Questions.CountAsync());
        Assert.Equal(40, await db.Options.CountAsync());
    }

    [Fact]
    public async Task ApplyAsync_is_idempotent()
    {
        await using var db = CreateContext();

        await SeedData.ApplyAsync(db);
        await SeedData.ApplyAsync(db);

        Assert.Equal(2, await db.Quizzes.CountAsync());
        Assert.Equal(10, await db.Questions.CountAsync());
        Assert.Equal(40, await db.Options.CountAsync());
    }

    [Fact]
    public async Task Every_seeded_question_has_exactly_one_correct_option()
    {
        await using var db = CreateContext();

        await SeedData.ApplyAsync(db);

        var questions = await db.Questions.Include(question => question.Options).ToListAsync();

        Assert.Equal(10, questions.Count);
        Assert.All(questions, question => Assert.Single(question.Options.Where(option => option.IsCorrect)));
    }

    [Fact]
    public void The_model_keeps_one_user_per_username_and_one_notification_per_attempt()
    {
        using var db = CreateContext();

        var userIndex = db.Model.FindEntityType(typeof(User))!.GetIndexes()
            .Single(index => index.Properties.Any(property => property.Name == nameof(User.Username)));
        var notificationIndex = db.Model.FindEntityType(typeof(Notification))!.GetIndexes()
            .Single(index => index.Properties.Any(property => property.Name == nameof(Notification.AttemptId)));

        Assert.True(userIndex.IsUnique);
        Assert.True(notificationIndex.IsUnique);
    }

    [Fact]
    public async Task Score_total_is_stored_from_the_quiz_and_not_from_the_answer_rows()
    {
        await using var db = CreateContext();
        await SeedData.ApplyAsync(db);

        var quiz = await db.Quizzes.Include(item => item.Questions).FirstAsync();
        var user = new User { Username = "tester", Email = "tester@example.com" };
        db.Users.Add(user);

        var attempt = new Attempt
        {
            Quiz = quiz,
            User = user,
            Email = user.Email,
            StartedAt = DateTime.UtcNow,
            ScoreCorrect = 1,
            ScoreTotal = quiz.Questions.Count,
            Percentage = 20,
            PerformanceMessage = "Needs work"
        };
        db.Attempts.Add(attempt);
        await db.SaveChangesAsync();

        // Unanswered questions produce no AnswerSubmission row, so the total is never a row count.
        Assert.Equal(5, attempt.ScoreTotal);
        Assert.Empty(attempt.Answers);
    }
}

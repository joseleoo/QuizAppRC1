using System.Reflection;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using QuizApp.Api.Data.Entities;

namespace QuizApp.Api.Data;

/// <summary>
/// Loads the bundled seed content (`Data/seed.json`) into the database. Idempotent: a quiz whose
/// title already exists is skipped, so the seeder can run on every startup. The same method is
/// used by the tests, so there is exactly one implementation of the seed.
/// </summary>
public static class SeedData
{
    private const string ResourceName = "QuizApp.Api.Data.seed.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task ApplyAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        var seed = await ReadAsync(cancellationToken);

        foreach (var quiz in seed.Quizzes)
        {
            if (await db.Quizzes.AnyAsync(existing => existing.Title == quiz.Title, cancellationToken))
            {
                continue;
            }

            db.Quizzes.Add(new Quiz
            {
                Title = quiz.Title,
                Description = quiz.Description,
                CreatedAt = DateTime.UtcNow,
                Questions = quiz.Questions.Select((question, questionIndex) => new Question
                {
                    Text = question.Text,
                    Explanation = question.Explanation,
                    Position = questionIndex + 1,
                    Options = question.Options.Select((option, optionIndex) => new Option
                    {
                        Text = option.Text,
                        IsCorrect = option.IsCorrect,
                        Position = optionIndex + 1
                    }).ToList()
                }).ToList()
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task<SeedFile> ReadAsync(CancellationToken cancellationToken)
    {
        await using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Seed resource '{ResourceName}' was not found.");

        return await JsonSerializer.DeserializeAsync<SeedFile>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("The seed file is empty.");
    }

    private sealed record SeedFile(List<SeedQuiz> Quizzes);

    private sealed record SeedQuiz(string Title, string? Description, List<SeedQuestion> Questions);

    private sealed record SeedQuestion(string Text, string? Explanation, List<SeedOption> Options);

    private sealed record SeedOption(string Text, bool IsCorrect);
}

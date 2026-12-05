using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using QuizApp.Api.Contracts;
using QuizApp.Api.Data;

namespace QuizApp.Api.Tests.Endpoints;

public class QuizEndpointsTests : IClassFixture<QuizApiFactory>
{
    private readonly HttpClient _client;

    public QuizEndpointsTests(QuizApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task The_catalogue_lists_the_seeded_quizzes_with_their_question_count()
    {
        var quizzes = await _client.GetFromJsonAsync<List<QuizSummaryResponse>>("/api/quizzes");

        Assert.NotNull(quizzes);
        Assert.Equal(2, quizzes!.Count);
        Assert.All(quizzes, quiz => Assert.Equal(5, quiz.QuestionCount));
        Assert.Equal(
            quizzes.Select(quiz => quiz.Title).Order(),
            quizzes.Select(quiz => quiz.Title));
    }

    [Fact]
    public async Task A_quiz_returns_its_questions_and_options_in_order()
    {
        var id = await FirstQuizIdAsync();

        var detail = await _client.GetFromJsonAsync<QuizDetailResponse>($"/api/quizzes/{id}");

        Assert.NotNull(detail);
        Assert.Equal(5, detail!.Questions.Count);
        Assert.All(detail.Questions, question => Assert.Equal(4, question.Options.Count));
        Assert.Equal(
            detail.Questions.Select(question => question.Position).Order(),
            detail.Questions.Select(question => question.Position));
    }

    [Fact]
    public async Task A_quiz_never_carries_the_answer_key()
    {
        var id = await FirstQuizIdAsync();

        var response = await _client.GetAsync($"/api/quizzes/{id}");
        var payload = await response.Content.ReadAsStringAsync();

        // No correctness flag, under any name.
        Assert.DoesNotContain("isCorrect", payload, StringComparison.OrdinalIgnoreCase);

        // And no explanation: the explanation states the answer.
        foreach (var explanation in await SeedExplanationsAsync())
        {
            Assert.DoesNotContain(explanation, payload);
        }
    }

    [Fact]
    public async Task An_unknown_quiz_returns_404()
    {
        var response = await _client.GetAsync("/api/quizzes/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<int> FirstQuizIdAsync()
    {
        var quizzes = await _client.GetFromJsonAsync<List<QuizSummaryResponse>>("/api/quizzes");

        return quizzes!.First().Id;
    }

    /// <summary>
    /// The explanations straight from the seed, so the containment test does not depend on a
    /// hard-coded sentence and survives any change to the seed content.
    /// </summary>
    private static async Task<List<string>> SeedExplanationsAsync()
    {
        await using var stream = typeof(AppDbContext).Assembly
            .GetManifestResourceStream("QuizApp.Api.Data.seed.json")!;

        using var document = await JsonDocument.ParseAsync(stream);

        return document.RootElement
            .GetProperty("quizzes")
            .EnumerateArray()
            .SelectMany(quiz => quiz.GetProperty("questions").EnumerateArray())
            .Select(question => question.GetProperty("explanation").GetString()!)
            .Where(explanation => explanation.Length > 0)
            .ToList();
    }
}

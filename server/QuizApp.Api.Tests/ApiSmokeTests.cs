using System.Net;

namespace QuizApp.Api.Tests;

/// <summary>Proves the HTTP host boots in the test environment and answers requests.</summary>
public class ApiSmokeTests : IClassFixture<QuizApiFactory>
{
    private readonly HttpClient _client;

    public ApiSmokeTests(QuizApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task The_api_boots_and_answers()
    {
        var response = await _client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("QuizAppRC1 API", await response.Content.ReadAsStringAsync());
    }
}

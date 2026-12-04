using QuizApp.Api.Domain;

namespace QuizApp.Api.Tests.Domain;

public class PerformanceMessageFactoryTests
{
    private readonly PerformanceMessageFactory _factory = new();

    [Theory]
    [InlineData(100, "Excellent!")]
    [InlineData(90, "Excellent!")]
    [InlineData(89, "Great!")]
    [InlineData(70, "Great!")]
    [InlineData(69, "Passed")]
    [InlineData(50, "Passed")]
    [InlineData(49, "Needs work")]
    [InlineData(0, "Needs work")]
    public void ForPercentage_returns_the_message_of_the_band(int percentage, string expected)
    {
        Assert.Equal(expected, _factory.ForPercentage(percentage));
    }

    [Fact]
    public void ForPercentage_varies_with_the_score()
    {
        var messages = new[] { 100, 80, 60, 10 }
            .Select(p => _factory.ForPercentage(p))
            .ToArray();

        Assert.Equal(messages.Length, messages.Distinct().Count());
    }
}

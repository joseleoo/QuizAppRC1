using QuizApp.Api.Domain;

namespace QuizApp.Api.Tests.Domain;

/// <summary>
/// The API result and the completion email must show the same band, so the percentage
/// produced by the scorer has to drive the message factory unchanged.
/// </summary>
public class ScoreToPerformanceMessageTests
{
    [Fact]
    public void The_scored_percentage_drives_the_performance_message()
    {
        var scorer = new QuizScorer();
        var factory = new PerformanceMessageFactory();

        var excellent = scorer.Score(Questions(3), Selections(3));
        var passed = scorer.Score(Questions(3), Selections(2));
        var needsWork = scorer.Score(Questions(3), Selections(1));

        Assert.Equal("Excellent!", factory.ForPercentage(excellent.Percentage));
        Assert.Equal("Passed", factory.ForPercentage(passed.Percentage));
        Assert.Equal("Needs work", factory.ForPercentage(needsWork.Percentage));
    }

    private static List<ScoringQuestion> Questions(int count) =>
        Enumerable.Range(1, count).Select(i => new ScoringQuestion(i, i * 10)).ToList();

    private static Dictionary<int, int> Selections(int correctCount) =>
        Enumerable.Range(1, correctCount).ToDictionary(i => i, i => i * 10);
}

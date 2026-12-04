using QuizApp.Api.Domain;

namespace QuizApp.Api.Tests.Domain;

public class QuizScorerTests
{
    private readonly QuizScorer _scorer = new();

    private static ScoringQuestion Question(int id, int correctOptionId) => new(id, correctOptionId);

    [Fact]
    public void Score_marks_the_correct_selection_as_correct()
    {
        var result = _scorer.Score(
            [Question(1, 10)],
            new Dictionary<int, int> { [1] = 10 });

        Assert.Equal(1, result.CorrectCount);
        Assert.Equal(1, result.TotalQuestions);
        Assert.True(result.Questions.Single().IsCorrect);
        Assert.Equal(10, result.Questions.Single().SelectedOptionId);
    }

    [Fact]
    public void Score_marks_a_wrong_selection_as_incorrect()
    {
        var result = _scorer.Score(
            [Question(1, 10)],
            new Dictionary<int, int> { [1] = 11 });

        Assert.Equal(0, result.CorrectCount);
        Assert.False(result.Questions.Single().IsCorrect);
    }

    [Fact]
    public void Score_keeps_the_selected_option_id_when_the_answer_is_wrong()
    {
        var result = _scorer.Score(
            [Question(1, 10)],
            new Dictionary<int, int> { [1] = 11 });

        Assert.Equal(11, result.Questions.Single().SelectedOptionId);
        Assert.False(result.Questions.Single().IsCorrect);
    }

    [Fact]
    public void Score_counts_an_unanswered_question_as_incorrect()
    {
        var result = _scorer.Score(
            [Question(1, 10)],
            new Dictionary<int, int>());

        Assert.Equal(0, result.CorrectCount);
        Assert.Equal(1, result.TotalQuestions);
        Assert.False(result.Questions.Single().IsCorrect);
        Assert.Null(result.Questions.Single().SelectedOptionId);
    }

    [Fact]
    public void Score_ignores_selections_for_unknown_questions()
    {
        var result = _scorer.Score(
            [Question(1, 10)],
            new Dictionary<int, int> { [1] = 10, [99] = 10 });

        Assert.Equal(1, result.CorrectCount);
        Assert.Equal(1, result.TotalQuestions);
        Assert.Single(result.Questions);
    }

    [Fact]
    public void Score_computes_the_percentage_over_all_questions()
    {
        var result = _scorer.Score(
            [Question(1, 10), Question(2, 20), Question(3, 30), Question(4, 40)],
            new Dictionary<int, int> { [1] = 10, [2] = 21, [3] = 30, [4] = 41 });

        Assert.Equal(2, result.CorrectCount);
        Assert.Equal(4, result.TotalQuestions);
        Assert.Equal(50, result.Percentage);
    }

    [Fact]
    public void Score_rounds_the_percentage_away_from_zero()
    {
        var questions = Enumerable.Range(1, 8).Select(i => Question(i, i * 10)).ToList();
        var selections = new Dictionary<int, int> { [1] = 10 };

        var result = _scorer.Score(questions, selections);

        Assert.Equal(1, result.CorrectCount);
        Assert.Equal(13, result.Percentage);
    }

    [Fact]
    public void Score_of_a_quiz_without_questions_is_zero_percent()
    {
        var result = _scorer.Score([], new Dictionary<int, int>());

        Assert.Equal(0, result.CorrectCount);
        Assert.Equal(0, result.TotalQuestions);
        Assert.Equal(0, result.Percentage);
        Assert.Empty(result.Questions);
    }
}

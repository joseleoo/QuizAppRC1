namespace QuizApp.Api.Domain;

/// <summary>
/// A question reduced to the one fact the scorer needs: which option is the key.
/// Keeping this free of entity types is what makes the scorer a pure function.
/// </summary>
public sealed record ScoringQuestion(int QuestionId, int CorrectOptionId);

/// <summary>The outcome for a single question.</summary>
public sealed record ScoredQuestion(int QuestionId, int? SelectedOptionId, bool IsCorrect);

/// <summary>The outcome of scoring an attempt.</summary>
public sealed record ScoreResult(
    int CorrectCount,
    int TotalQuestions,
    int Percentage,
    IReadOnlyList<ScoredQuestion> Questions);

/// <summary>
/// Scores an attempt: one correct option per question, every question weighted equally.
/// </summary>
public sealed class QuizScorer
{
    public ScoreResult Score(
        IReadOnlyCollection<ScoringQuestion> questions,
        IReadOnlyDictionary<int, int> selectedOptionIds)
    {
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(selectedOptionIds);

        var scored = new List<ScoredQuestion>(questions.Count);
        var correctCount = 0;

        foreach (var question in questions)
        {
            var answered = selectedOptionIds.TryGetValue(question.QuestionId, out var selectedOptionId);
            var isCorrect = answered && selectedOptionId == question.CorrectOptionId;

            if (isCorrect)
            {
                correctCount++;
            }

            scored.Add(new ScoredQuestion(question.QuestionId, answered ? selectedOptionId : null, isCorrect));
        }

        var totalQuestions = questions.Count;
        var percentage = totalQuestions == 0
            ? 0
            : (int)Math.Round(correctCount * 100d / totalQuestions, MidpointRounding.AwayFromZero);

        return new ScoreResult(correctCount, totalQuestions, percentage, scored);
    }
}

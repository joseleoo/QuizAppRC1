namespace QuizApp.Api.Data.Entities;

/// <summary>The learner's answer to one question inside an attempt.</summary>
public class AnswerSubmission
{
    public int Id { get; set; }

    public int AttemptId { get; set; }

    public Attempt Attempt { get; set; } = null!;

    public int QuestionId { get; set; }

    public Question Question { get; set; } = null!;

    public int SelectedOptionId { get; set; }

    public Option SelectedOption { get; set; } = null!;

    /// <summary>Snapshot of the outcome taken at scoring time.</summary>
    public bool IsCorrect { get; set; }

    public DateTime AnsweredAt { get; set; }
}

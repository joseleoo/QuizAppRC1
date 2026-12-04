namespace QuizApp.Api.Data.Entities;

/// <summary>An answer choice of a question.</summary>
public class Option
{
    public int Id { get; set; }

    public int QuestionId { get; set; }

    public Question Question { get; set; } = null!;

    public string Text { get; set; } = string.Empty;

    /// <summary>The answer key. Only the entity carries it — DTOs never do.</summary>
    public bool IsCorrect { get; set; }

    /// <summary>1-based position inside the question.</summary>
    public int Position { get; set; }
}

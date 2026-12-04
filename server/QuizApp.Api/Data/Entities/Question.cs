namespace QuizApp.Api.Data.Entities;

/// <summary>A question inside a quiz.</summary>
public class Question
{
    public int Id { get; set; }

    public int QuizId { get; set; }

    public Quiz Quiz { get; set; } = null!;

    public string Text { get; set; } = string.Empty;

    /// <summary>Shown in the result breakdown, never in a read response before submission.</summary>
    public string? Explanation { get; set; }

    /// <summary>1-based position inside the quiz.</summary>
    public int Position { get; set; }

    public List<Option> Options { get; set; } = [];
}

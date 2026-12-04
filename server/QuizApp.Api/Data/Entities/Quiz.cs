namespace QuizApp.Api.Data.Entities;

/// <summary>A quiz about AI development concepts.</summary>
public class Quiz
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<Question> Questions { get; set; } = [];
}

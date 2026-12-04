namespace QuizApp.Api.Data.Entities;

/// <summary>
/// One run of a quiz by one learner. History is immutable: a retake creates a new row.
/// </summary>
public class Attempt
{
    public int Id { get; set; }

    public int QuizId { get; set; }

    public Quiz Quiz { get; set; } = null!;

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    /// <summary>Snapshot of the contact address used when the attempt started.</summary>
    public string Email { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; }

    /// <summary>Null while the attempt is still open.</summary>
    public DateTime? CompletedAt { get; set; }

    public int ScoreCorrect { get; set; }

    /// <summary>The quiz's question count — unanswered questions produce no answer row.</summary>
    public int ScoreTotal { get; set; }

    public int Percentage { get; set; }

    public string? PerformanceMessage { get; set; }

    public List<AnswerSubmission> Answers { get; set; } = [];

    public Notification? Notification { get; set; }
}

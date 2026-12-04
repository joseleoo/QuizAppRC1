namespace QuizApp.Api.Data.Entities;

/// <summary>Delivery state of the results email for one attempt.</summary>
public class Notification
{
    public int Id { get; set; }

    /// <summary>One notification per attempt.</summary>
    public int AttemptId { get; set; }

    public Attempt Attempt { get; set; } = null!;

    public NotificationStatus Status { get; set; } = NotificationStatus.Pending;

    public int RetryCount { get; set; }

    public string? LastError { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? SentAt { get; set; }
}

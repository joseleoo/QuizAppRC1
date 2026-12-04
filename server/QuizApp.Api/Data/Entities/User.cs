namespace QuizApp.Api.Data.Entities;

/// <summary>
/// A learner. There is no authentication in RC1 — the username identifies the learner and the
/// email is the contact address used for the notification.
/// </summary>
public class User
{
    public int Id { get; set; }

    public string Username { get; set; } = string.Empty;

    /// <summary>Contact address; every attempt keeps its own snapshot of it.</summary>
    public string Email { get; set; } = string.Empty;
}

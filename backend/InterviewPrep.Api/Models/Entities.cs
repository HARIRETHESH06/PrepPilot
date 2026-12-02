namespace InterviewPrep.Api.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<InterviewSession> Sessions { get; set; } = new();
}

/// <summary>One practice interview: a role, a level, and a list of questions.</summary>
public class InterviewSession
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public string Role { get; set; } = "";
    public string Level { get; set; } = "Fresher";

    /// <summary>"Role" (questions for a job role) or "Resume" (questions generated from an uploaded resume).</summary>
    public string Source { get; set; } = "Role";

    /// <summary>Seconds allowed per question. 0 means no timer.</summary>
    public int TimeLimitSeconds { get; set; }

    /// <summary>When true, the AI may add one follow-up question after each main question.</summary>
    public bool FollowUpsEnabled { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public double? AverageScore { get; set; }

    public List<InterviewQuestion> Questions { get; set; } = new();
}

public class InterviewQuestion
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public InterviewSession Session { get; set; } = null!;

    public int Order { get; set; }
    public string Text { get; set; } = "";

    /// <summary>Short label such as "Async/Await". Used by the dashboard's weak-topics view.</summary>
    public string? Topic { get; set; }

    /// <summary>True for a question the AI added after the candidate's answer.</summary>
    public bool IsFollowUp { get; set; }
    public int? ParentQuestionId { get; set; }

    // Filled in once the user answers.
    public string? Answer { get; set; }
    public int? Score { get; set; }          // 0-10
    public string? Feedback { get; set; }
    public string? IdealAnswer { get; set; }
    public DateTime? AnsweredAt { get; set; }
}

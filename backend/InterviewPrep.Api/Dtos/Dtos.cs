using System.ComponentModel.DataAnnotations;

namespace InterviewPrep.Api.Dtos;

// ---------- Auth ----------
public class RegisterRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = "";

    [Required, EmailAddress, StringLength(200)]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = "";
}

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required]
    public string Password { get; set; } = "";
}

public class AuthResponse
{
    public string Token { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
}

// ---------- Profile ----------
public class ProfileDto
{
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public class UpdateProfileRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = "";

    /// <summary>Only needed when changing the password.</summary>
    public string? CurrentPassword { get; set; }

    [StringLength(100, MinimumLength = 8)]
    public string? NewPassword { get; set; }
}

// ---------- Interviews ----------
public class StartInterviewRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Role { get; set; } = "";

    public string Level { get; set; } = "Fresher";

    [Range(3, 10)]
    public int QuestionCount { get; set; } = 5;

    /// <summary>Seconds per question; 0 = no timer.</summary>
    [Range(0, 600)]
    public int TimeLimitSeconds { get; set; }

    public bool FollowUps { get; set; } = true;
}

public class ResumeInterviewRequest
{
    [Required]
    public IFormFile File { get; set; } = null!;

    public string Level { get; set; } = "Fresher";

    [Range(3, 10)]
    public int QuestionCount { get; set; } = 5;

    [Range(0, 600)]
    public int TimeLimitSeconds { get; set; }

    public bool FollowUps { get; set; } = true;
}

public class SubmitAnswerRequest
{
    [StringLength(4000)]
    public string Answer { get; set; } = "";

    /// <summary>Set by the browser when the countdown ended with nothing typed.</summary>
    public bool TimedOut { get; set; }
}

public class QuestionDto
{
    public int Id { get; set; }
    public int Order { get; set; }
    public string Text { get; set; } = "";
    public string? Topic { get; set; }
    public bool IsFollowUp { get; set; }
    public bool Answered { get; set; }
    public string? Answer { get; set; }
    public int? Score { get; set; }
    public string? Feedback { get; set; }
    public string? IdealAnswer { get; set; }
}

public class SessionSummaryDto
{
    public int Id { get; set; }
    public string Role { get; set; } = "";
    public string Level { get; set; } = "";
    public string Source { get; set; } = "Role";
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public double? AverageScore { get; set; }
    public int TotalQuestions { get; set; }
    public int AnsweredQuestions { get; set; }
}

public class SessionDetailDto : SessionSummaryDto
{
    public int TimeLimitSeconds { get; set; }
    public bool FollowUpsEnabled { get; set; }
    public List<QuestionDto> Questions { get; set; } = new();
}

public class AnswerResultDto
{
    public int Score { get; set; }
    public string Feedback { get; set; } = "";
    public string IdealAnswer { get; set; } = "";
    public bool SessionCompleted { get; set; }
    public double? SessionAverageScore { get; set; }

    /// <summary>A follow-up question the AI inserted right after this one (null if none).</summary>
    public QuestionDto? FollowUp { get; set; }
}

// ---------- Dashboard ----------
public class TrendPointDto
{
    public int SessionId { get; set; }
    public DateTime Date { get; set; }
    public string Role { get; set; } = "";
    public double Score { get; set; }
}

public class RoleStatDto
{
    public string Role { get; set; } = "";
    public int Sessions { get; set; }
    public double AverageScore { get; set; }
}

public class TopicStatDto
{
    public string Topic { get; set; } = "";
    public int Answered { get; set; }
    public double AverageScore { get; set; }
}

public class DashboardDto
{
    public int TotalSessions { get; set; }
    public int CompletedSessions { get; set; }
    public double? OverallAverage { get; set; }
    public double? BestScore { get; set; }
    public List<TrendPointDto> Trend { get; set; } = new();
    public List<RoleStatDto> ByRole { get; set; } = new();

    /// <summary>Topics sorted from weakest to strongest (lowest average first).</summary>
    public List<TopicStatDto> Topics { get; set; } = new();
}

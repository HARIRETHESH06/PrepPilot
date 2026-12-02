using InterviewPrep.Api.Models;

namespace InterviewPrep.Api.Dtos;

/// <summary>Entity to DTO mapping shared by the interview and resume controllers.</summary>
public static class SessionMapper
{
    public static QuestionDto ToDto(InterviewQuestion q) => new()
    {
        Id = q.Id,
        Order = q.Order,
        Text = q.Text,
        Topic = q.Topic,
        IsFollowUp = q.IsFollowUp,
        Answered = q.Answer != null,
        Answer = q.Answer,
        Score = q.Score,
        Feedback = q.Feedback,
        IdealAnswer = q.IdealAnswer
    };

    public static SessionDetailDto ToDetail(InterviewSession s) => new()
    {
        Id = s.Id,
        Role = s.Role,
        Level = s.Level,
        Source = s.Source,
        StartedAt = s.StartedAt,
        CompletedAt = s.CompletedAt,
        AverageScore = s.AverageScore,
        TotalQuestions = s.Questions.Count,
        AnsweredQuestions = s.Questions.Count(q => q.Answer != null),
        TimeLimitSeconds = s.TimeLimitSeconds,
        FollowUpsEnabled = s.FollowUpsEnabled,
        Questions = s.Questions.OrderBy(q => q.Order).Select(ToDto).ToList()
    };
}

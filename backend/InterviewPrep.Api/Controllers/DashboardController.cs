using System.Security.Claims;
using InterviewPrep.Api.Data;
using InterviewPrep.Api.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InterviewPrep.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DashboardController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var sessions = await db.Sessions
            .Where(s => s.UserId == userId)
            .Select(s => new { s.Id, s.Role, s.StartedAt, s.CompletedAt, s.AverageScore })
            .ToListAsync(ct);

        // Every answered question that has a topic (older questions from before topics existed are skipped).
        var scoredQuestions = await db.Questions
            .Where(q => q.Session.UserId == userId && q.Score != null && q.Topic != null)
            .Select(q => new { Topic = q.Topic!, Score = q.Score!.Value })
            .ToListAsync(ct);

        // Aggregations are done in memory: the data per user is small and this keeps the code easy to read.
        var completed = sessions.Where(s => s.AverageScore.HasValue).ToList();

        return new DashboardDto
        {
            TotalSessions = sessions.Count,
            CompletedSessions = completed.Count,
            OverallAverage = completed.Count > 0 ? Math.Round(completed.Average(s => s.AverageScore!.Value), 1) : null,
            BestScore = completed.Count > 0 ? completed.Max(s => s.AverageScore!.Value) : null,
            Trend = completed
                .OrderBy(s => s.CompletedAt)
                .TakeLast(10)
                .Select(s => new TrendPointDto
                {
                    SessionId = s.Id,
                    Date = s.CompletedAt!.Value,
                    Role = s.Role,
                    Score = s.AverageScore!.Value
                })
                .ToList(),
            ByRole = completed
                .GroupBy(s => s.Role, StringComparer.OrdinalIgnoreCase)
                .Select(g => new RoleStatDto
                {
                    Role = g.Key,
                    Sessions = g.Count(),
                    AverageScore = Math.Round(g.Average(s => s.AverageScore!.Value), 1)
                })
                .OrderByDescending(r => r.Sessions)
                .ToList(),
            // Weakest topics first, so the dashboard can tell the user what to study next.
            Topics = scoredQuestions
                .GroupBy(q => q.Topic, StringComparer.OrdinalIgnoreCase)
                .Select(g => new TopicStatDto
                {
                    Topic = g.Key,
                    Answered = g.Count(),
                    AverageScore = Math.Round(g.Average(q => q.Score), 1)
                })
                .OrderBy(t => t.AverageScore)
                .ThenByDescending(t => t.Answered)
                .Take(8)
                .ToList()
        };
    }
}

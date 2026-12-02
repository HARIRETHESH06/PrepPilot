using System.Security.Claims;
using InterviewPrep.Api.Data;
using InterviewPrep.Api.Dtos;
using InterviewPrep.Api.Models;
using InterviewPrep.Api.Services.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InterviewPrep.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class InterviewsController(AppDbContext db, IAiService ai) : ControllerBase
{
    public static readonly string[] Levels = ["Fresher", "Junior", "Mid-level"];

    private const string NoAnswerText = "(No answer: time ran out)";

    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Start a new practice interview; the AI generates the questions.</summary>
    [HttpPost]
    public async Task<ActionResult<SessionDetailDto>> Start(StartInterviewRequest req, CancellationToken ct)
    {
        var role = req.Role.Trim();
        var level = Levels.FirstOrDefault(l => l.Equals(req.Level, StringComparison.OrdinalIgnoreCase)) ?? "Fresher";

        var questions = await ai.GenerateQuestionsAsync(role, level, req.QuestionCount, ct);
        if (questions.Count == 0)
            return Problem(title: "Could not generate questions. Please try again.", statusCode: StatusCodes.Status502BadGateway);

        var session = new InterviewSession
        {
            UserId = UserId,
            Role = role,
            Level = level,
            Source = "Role",
            TimeLimitSeconds = req.TimeLimitSeconds,
            FollowUpsEnabled = req.FollowUps,
            Questions = questions.Select((q, i) => new InterviewQuestion
            {
                Order = i + 1,
                Text = q.Text,
                Topic = q.Topic
            }).ToList()
        };
        db.Sessions.Add(session);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(Get), new { id = session.Id }, SessionMapper.ToDetail(session));
    }

    /// <summary>History of the current user's sessions (newest first).</summary>
    [HttpGet]
    public async Task<ActionResult<List<SessionSummaryDto>>> List(CancellationToken ct)
    {
        var userId = UserId;
        return await db.Sessions
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.StartedAt)
            .Select(s => new SessionSummaryDto
            {
                Id = s.Id,
                Role = s.Role,
                Level = s.Level,
                Source = s.Source,
                StartedAt = s.StartedAt,
                CompletedAt = s.CompletedAt,
                AverageScore = s.AverageScore,
                TotalQuestions = s.Questions.Count,
                AnsweredQuestions = s.Questions.Count(q => q.Answer != null)
            })
            .ToListAsync(ct);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SessionDetailDto>> Get(int id, CancellationToken ct)
    {
        var userId = UserId;
        var session = await db.Sessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId, ct);

        return session is null ? NotFound() : SessionMapper.ToDetail(session);
    }

    /// <summary>Delete one of your own sessions and all its questions.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var userId = UserId;

        // Filtering by UserId means you can never delete someone else's session by guessing an id.
        var session = await db.Sessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId, ct);
        if (session is null) return NotFound();

        db.Sessions.Remove(session);
        await db.SaveChangesAsync(ct);
        return NoContent();
    }

    /// <summary>Submit an answer to one question; the AI scores it and may add a follow-up question.</summary>
    [HttpPost("{id:int}/questions/{questionId:int}/answer")]
    public async Task<ActionResult<AnswerResultDto>> Answer(
        int id, int questionId, SubmitAnswerRequest req, CancellationToken ct)
    {
        var userId = UserId;
        var session = await db.Sessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == id && s.UserId == userId, ct);
        if (session is null) return NotFound();

        var question = session.Questions.FirstOrDefault(q => q.Id == questionId);
        if (question is null) return NotFound();

        if (question.Answer is not null)
            return Conflict(new ProblemDetails { Title = "This question has already been answered." });

        var answer = (req.Answer ?? "").Trim();
        var noAnswer = answer.Length == 0;

        // An empty answer is only valid when the countdown ran out.
        if (noAnswer && !req.TimedOut)
            return BadRequest(new ProblemDetails { Title = "Please write an answer first." });

        // Ask for the evaluation and the follow-up at the same time; neither depends on the other.
        var evaluationTask = ai.EvaluateAnswerAsync(
            session.Role, session.Level, question.Text, noAnswer ? "(no answer given)" : answer, ct);

        var wantFollowUp = session.FollowUpsEnabled && !question.IsFollowUp && !noAnswer;
        var followUpTask = wantFollowUp
            ? ai.GenerateFollowUpAsync(session.Role, session.Level, question.Text, answer, ct)
            : Task.FromResult<string?>(null);

        await Task.WhenAll(evaluationTask, followUpTask);
        var result = await evaluationTask;
        var followUpText = (await followUpTask)?.Trim();

        var score = result.Score;
        var feedback = result.Feedback;
        if (noAnswer)
        {
            score = 0;
            feedback = "Time ran out before an answer was submitted. Read the model answer below, then try this one again next time.";
            answer = NoAnswerText;
        }

        question.Answer = answer;
        question.Score = score;
        question.Feedback = feedback;
        question.IdealAnswer = result.IdealAnswer;
        question.AnsweredAt = DateTime.UtcNow;

        // Insert the follow-up directly after this question and push the later ones down by one.
        InterviewQuestion? followUp = null;
        if (!string.IsNullOrEmpty(followUpText))
        {
            foreach (var later in session.Questions.Where(q => q.Order > question.Order))
                later.Order++;

            followUp = new InterviewQuestion
            {
                Order = question.Order + 1,
                Text = followUpText.Length > 500 ? followUpText[..500] : followUpText,
                Topic = question.Topic,
                IsFollowUp = true,
                ParentQuestionId = question.Id
            };
            session.Questions.Add(followUp);
        }

        // The session is only complete when every question (including a new follow-up) is answered.
        var completed = session.Questions.All(q => q.Answer != null);
        if (completed)
        {
            session.CompletedAt = DateTime.UtcNow;
            session.AverageScore = Math.Round(session.Questions.Average(q => q.Score!.Value), 1);
        }

        await db.SaveChangesAsync(ct);

        return new AnswerResultDto
        {
            Score = score,
            Feedback = feedback,
            IdealAnswer = result.IdealAnswer,
            SessionCompleted = completed,
            SessionAverageScore = session.AverageScore,
            FollowUp = followUp is null ? null : SessionMapper.ToDto(followUp)
        };
    }
}

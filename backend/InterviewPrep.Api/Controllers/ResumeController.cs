using System.Security.Claims;
using InterviewPrep.Api.Data;
using InterviewPrep.Api.Dtos;
using InterviewPrep.Api.Models;
using InterviewPrep.Api.Services;
using InterviewPrep.Api.Services.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InterviewPrep.Api.Controllers;

/// <summary>
/// Resume-based interviews. Kept in its own controller so the feature stays separate from role-based interviews.
/// After the session is created, answering works exactly like any other interview (InterviewsController).
/// </summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class ResumeController(AppDbContext db, IAiService ai, ResumeTextExtractor extractor) : ControllerBase
{
    /// <summary>Upload a resume (PDF, DOCX or TXT) and start an interview built from it.</summary>
    [HttpPost("interview")]
    [RequestSizeLimit(ResumeTextExtractor.MaxBytes + 512 * 1024)]   // file + a little room for the other form fields
    public async Task<ActionResult<SessionDetailDto>> Start([FromForm] ResumeInterviewRequest req, CancellationToken ct)
    {
        string text;
        try
        {
            text = await extractor.ExtractAsync(req.File, ct);
        }
        catch (ResumeReadException ex)
        {
            return BadRequest(new ProblemDetails { Title = ex.Message });
        }

        var level = InterviewsController.Levels
            .FirstOrDefault(l => l.Equals(req.Level, StringComparison.OrdinalIgnoreCase)) ?? "Fresher";

        var questions = await ai.GenerateResumeQuestionsAsync(text, level, req.QuestionCount, ct);
        if (questions.Count == 0)
            return Problem(title: "Could not generate questions from this resume. Please try again.", statusCode: StatusCodes.Status502BadGateway);

        // Only the generated questions are stored. The resume file and its text are not saved.
        var session = new InterviewSession
        {
            UserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
            Role = "Resume-based interview",
            Level = level,
            Source = "Resume",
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

        return Ok(SessionMapper.ToDetail(session));
    }
}

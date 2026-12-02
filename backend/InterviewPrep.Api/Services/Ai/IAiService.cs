namespace InterviewPrep.Api.Services.Ai;

/// <summary>A generated question plus a short topic label (e.g. "Async/Await") for the weak-topics view.</summary>
public record GeneratedQuestion(string Text, string Topic);

public record AnswerEvaluation(int Score, string Feedback, string IdealAnswer);

/// <summary>
/// Everything the app needs from "the AI". Controllers only know this interface,
/// so the provider (Gemini, mock, or anything else) can be swapped without touching them.
/// </summary>
public interface IAiService
{
    /// <summary>"gemini" when a real API key is configured, otherwise "demo".</summary>
    string Mode { get; }

    Task<List<GeneratedQuestion>> GenerateQuestionsAsync(string role, string level, int count, CancellationToken ct);

    /// <summary>Questions based on the text of the candidate's resume.</summary>
    Task<List<GeneratedQuestion>> GenerateResumeQuestionsAsync(string resumeText, string level, int count, CancellationToken ct);

    Task<AnswerEvaluation> EvaluateAnswerAsync(
        string role, string level, string question, string answer, CancellationToken ct);

    /// <summary>One follow-up question that digs into the candidate's answer, or null if there isn't a good one.</summary>
    Task<string?> GenerateFollowUpAsync(
        string role, string level, string question, string answer, CancellationToken ct);
}

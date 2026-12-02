namespace InterviewPrep.Api.Services.Ai;

/// <summary>
/// The IAiService the app actually uses. Uses Gemini when an API key is configured and
/// quietly falls back to the demo AI if Gemini errors out (quota, network, bad JSON),
/// so a flaky external API never breaks the user's session.
/// </summary>
public class ResilientAiService(
    GeminiAiService gemini,
    MockAiService mock,
    ILogger<ResilientAiService> logger) : IAiService
{
    public string Mode => gemini.IsConfigured ? "gemini" : "demo";

    public Task<List<GeneratedQuestion>> GenerateQuestionsAsync(string role, string level, int count, CancellationToken ct) =>
        WithFallback(
            () => gemini.GenerateQuestionsAsync(role, level, count, ct),
            () => mock.GenerateQuestionsAsync(role, level, count, ct),
            ct, "question generation");

    public Task<List<GeneratedQuestion>> GenerateResumeQuestionsAsync(string resumeText, string level, int count, CancellationToken ct) =>
        WithFallback(
            () => gemini.GenerateResumeQuestionsAsync(resumeText, level, count, ct),
            () => mock.GenerateResumeQuestionsAsync(resumeText, level, count, ct),
            ct, "resume question generation");

    public Task<AnswerEvaluation> EvaluateAnswerAsync(string role, string level, string question, string answer, CancellationToken ct) =>
        WithFallback(
            () => gemini.EvaluateAnswerAsync(role, level, question, answer, ct),
            () => mock.EvaluateAnswerAsync(role, level, question, answer, ct),
            ct, "answer evaluation");

    public Task<string?> GenerateFollowUpAsync(string role, string level, string question, string answer, CancellationToken ct) =>
        WithFallback(
            () => gemini.GenerateFollowUpAsync(role, level, question, answer, ct),
            () => mock.GenerateFollowUpAsync(role, level, question, answer, ct),
            ct, "follow-up generation");

    /// <summary>Try Gemini first (when configured); on any failure log it and use the demo AI.</summary>
    private async Task<T> WithFallback<T>(Func<Task<T>> useGemini, Func<Task<T>> useMock, CancellationToken ct, string what)
    {
        if (gemini.IsConfigured)
        {
            try
            {
                return await useGemini();
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning(ex, "Gemini {What} failed; using demo AI.", what);
            }
        }
        return await useMock();
    }
}

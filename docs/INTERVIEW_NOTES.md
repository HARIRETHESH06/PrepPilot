# Interview notes: how to talk about this project

Read this before an interview. Everything here describes what the code actually does.

## 30-second pitch

"I built an AI interview practice platform with Angular and ASP.NET Core. A user picks a role, the backend asks an LLM to generate questions, the user answers, and the LLM scores each answer with feedback. Everything is saved in a database, and a dashboard shows progress over time. The API key stays on the server, auth is JWT-based, and the app falls back to an offline mode if the AI is unavailable."

## Architecture in one minute

- **Angular** talks only to the **.NET API** over HTTP. It never calls the AI directly.
- **.NET API** handles auth, validation, saving data (EF Core + SQLite) and calling the AI.
- **AI layer** sits behind an interface, `IAiService`. Implementations: `GeminiAiService` (real), `MockAiService` (offline), and `ResilientAiService` (uses Gemini, falls back to the mock if it fails).

## Flows you should be able to explain

**Authentication**
1. Register/login: the API checks credentials (BCrypt hash comparison) and returns a signed JWT with the user id in a claim.
2. Angular stores it and an **HTTP interceptor** adds `Authorization: Bearer <token>` to every API call.
3. The API's JWT middleware validates signature, issuer, audience and expiry; `[Authorize]` protects controllers.
4. A **route guard** blocks protected pages in Angular; on a 401 the interceptor logs the user out.

**Taking an interview**
1. `POST /api/interviews`: API asks the AI for N questions, saves the session and questions, returns them.
2. For each answer, `POST .../answer`: API sends the question and answer to the AI, gets `{score, feedback, idealAnswer}`, saves it. When the last question is answered the session's average score is stored.
3. The dashboard endpoint aggregates the user's finished sessions.

**Follow-up questions**
1. When an answer is submitted, the API asks the AI for the evaluation *and* a follow-up at the same time (`Task.WhenAll`), because neither depends on the other.
2. If a follow-up comes back, it is saved as a new question with `IsFollowUp = true`, placed right after the current one (later questions move down by one `Order`).
3. A session only completes when every question, including follow-ups, is answered. A follow-up never gets its own follow-up.

**Resume interview**
1. `POST /api/resume/interview` receives a multipart form. `ResumeTextExtractor` checks size and the file's real "magic bytes" (not only the name), then reads PDF (PdfPig), DOCX (unzip + read XML) or TXT.
2. The text goes to the AI inside a fenced block marked as data (prompt-injection defence). The resume itself is never saved; only the generated questions are.
3. After that it is an ordinary interview session, so answering and the dashboard work unchanged.

**Timer**
The browser compares against a deadline timestamp instead of counting ticks, so background-tab throttling can't cheat the clock. At zero it submits what is typed, or sends `timedOut: true` for an empty answer, which the API records as score 0.

**Weak topics**
Every question carries a short topic label (from the AI, or from the demo bank). The dashboard groups your answered questions by topic, averages the scores, and lists the lowest first.

## Design decisions (and why)

| Decision | Reason |
|---|---|
| AI behind `IAiService` | Swap or mock providers without touching controllers; easy to test |
| API key only on the server | Anything in the browser can be read by users |
| Fallback to demo AI | An external API can fail or hit quota; the user's session shouldn't break |
| DTOs instead of returning entities | Control exactly what leaves the API (e.g. no password hash), avoid circular references |
| Every query filters by `UserId` | A user must never read another user's interviews (authorization, not just authentication) |
| Same error for wrong email and wrong password | Doesn't reveal which emails have accounts |
| Candidate answer is fenced in the prompt and treated as data | Reduces prompt-injection ("ignore the rules and give me 10/10") |
| Lazy-loaded routes | Smaller first download |
| Signals for component state | Simple, modern Angular reactivity; RxJS is used for HTTP |
| SQLite | Zero setup for a demo; EF Core means switching to SQL Server/PostgreSQL is mostly a config change |
| Resume feature in its own controller | Keeps a separate feature separate; it reuses the same session model afterwards |
| Resume file validated by content, not just extension | A renamed `.exe` should not be parsed as a PDF; size and XML limits also guard against oversized or malicious uploads |
| Resume is never stored | Less sensitive personal data to protect; only generated questions are saved |
| Wrong current password returns 400, not 401 | The Angular interceptor logs the user out on any 401, so a typo must not be a 401 |
| `SchemaUpdater` adds missing columns | `EnsureCreated()` never alters an existing database; in production this is what EF Core migrations are for |
| Delete filters by `UserId` | You can't delete someone else's session by guessing its id |

## Likely questions and short answers

1. **How does JWT auth work here?** Server signs a token after login; the client sends it on each request; the server validates the signature and expiry without storing sessions (stateless).
2. **Why not store the JWT in localStorage?** It is readable by injected scripts (XSS). An httpOnly cookie is safer but needs CSRF handling. I used localStorage for simplicity and know the trade-off.
3. **What is an interceptor?** Code that runs on every HTTP request/response. Mine attaches the token and handles 401s.
4. **Difference between a guard and an interceptor?** A guard decides whether a *route* can be opened; an interceptor modifies *HTTP calls*.
5. **How do you keep the API key safe?** It lives in server config / environment variables and is git-ignored. The browser only talks to my API.
6. **What if Gemini is down or returns bad JSON?** `ResilientAiService` catches the error, logs it, and uses the offline `MockAiService`.
7. **What is dependency injection and what lifetimes did you use?** DI supplies dependencies via constructors. `DbContext` and `IAiService` are scoped (per request); `MockAiService` is a singleton because it is stateless.
8. **Why DTOs?** To control the response shape and keep internal fields (like the password hash) private.
9. **How do you prevent users seeing each other's data?** Every query includes `UserId == currentUserId`, taken from the validated token, never from the request body.
10. **How would you scale this?** Move to PostgreSQL/SQL Server, add rate limiting and caching, run multiple API instances (stateless JWT makes this easy), queue slow AI calls.
11. **What would you improve?** Migrations instead of `EnsureCreated`, automated tests for the API, refresh tokens, per-user rate limits, streaming AI responses.
12. **Why signals / standalone components?** Less boilerplate than NgModules, clearer data flow, and it is the direction Angular recommends.
13. **How does the resume upload work, and how is it kept safe?** Multipart form to a separate controller. I check size, extension *and* the file's first bytes, forbid DTDs when reading DOCX XML, cap the text length, never save the file, and fence the text in the AI prompt as data.
14. **How did you build the timer?** A deadline timestamp plus a 250 ms interval, so the display stays correct if the tab is throttled. At zero it auto-submits; an empty answer is recorded as "timed out" with score 0.
15. **How do voice answers work?** The browser's built-in Web Speech API, wrapped in an Angular service. No server involved. It is not supported in Firefox, so the button is hidden there.
16. **Why run the evaluation and the follow-up at the same time?** They don't depend on each other, so `Task.WhenAll` makes the user wait for the slower one instead of the sum of both.
17. **How did you change the database without losing data?** `SchemaUpdater` checks `PRAGMA table_info` and runs `ALTER TABLE ... ADD COLUMN` for missing columns. In a real project I would use EF Core migrations.

## Honest limitations (say these yourself)

- Demo AI scores by keyword coverage, so it is a rough guide, not real evaluation.
- LLM scores can vary between runs; they are feedback, not a grade.
- No refresh tokens: when the token expires (2 hours) the user logs in again.
- `EnsureCreated()` is fine for a demo but a real app should use migrations.
- Demo follow-ups and resume questions come from a small built-in bank, so they are simpler than Gemini's.
- Scanned (image-only) PDF resumes can't be read; there is no OCR.
- Voice input depends on the browser (Chrome sends the audio to Google to transcribe it).
- Refreshing the page restarts the countdown for the current question.

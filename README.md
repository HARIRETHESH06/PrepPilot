# PrepPilot – AI-Powered Interview Preparation Platform

Practice interviews with an AI interviewer. Pick a role, answer questions in a chat-style flow, get a score (0-10), written feedback and a model answer for every question, then track your progress on a dashboard.

**Stack:** Angular 22 (standalone components, signals) · ASP.NET Core 8 Web API · Entity Framework Core + SQLite · JWT auth · Google Gemini (optional, with a built-in offline "demo AI").

```
Angular app  ──HTTP + JWT──▶  ASP.NET Core API  ──▶  SQLite (users, sessions, questions)
 (localhost:4200)             (localhost:5080)   └──▶  Gemini API (key stays on the server)
                                                      └─ falls back to the demo AI if no key / on error
```

## Features

- Register / log in (BCrypt-hashed passwords, JWT tokens)
- Start an interview for any role, at Fresher / Junior / Mid-level, with 3-10 questions
- AI-generated questions; each answer is scored with feedback and an ideal answer
- Resume unfinished interviews, review finished ones
- Dashboard: totals, average and best score, score trend, per-role averages, history
- **Timer per question** (1, 2, 3 or 5 minutes). When it hits zero the answer is submitted automatically
- **Voice answers**: speak instead of typing (browser speech recognition; Chrome, Edge, Safari)
- **Follow-up questions**: the interviewer digs into your answer, like a real interview (can be switched off)
- **Weak topics**: every question has a topic; the dashboard ranks your weakest topics and links to practise them
- **Resume interview**: upload a PDF, DOCX or TXT resume and get questions about your own projects and skills
- **Delete a session** from your history, and **edit your profile** (name and password)
- Works with **no API key** (demo AI with a built-in question bank for .NET, Angular, SQL, JavaScript, Git and more)

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 22+](https://nodejs.org) and npm
- Optional: a free [Gemini API key](https://aistudio.google.com/apikey) for real AI questions and feedback

## Run it

Open two terminals in the project folder.

**1. Backend (API on http://localhost:5080)**

```bash
cd backend/InterviewPrep.Api
dotnet restore
dotnet run
```

The SQLite database (`interviewprep.db`) is created automatically on first run. API docs (Swagger) are at http://localhost:5080/swagger.

> **Updating from an earlier version?** Keep your existing `interviewprep.db`. On start-up the API adds the new columns it needs and keeps your data (see `Data/SchemaUpdater.cs`). This version also adds one NuGet package (`UglyToad.PdfPig`, used to read PDF resumes), which `dotnet restore` downloads for you.

**2. Frontend (app on http://localhost:4200)**

```bash
cd frontend
npm install
npm start
```

Open http://localhost:4200, register an account, and start an interview.

## Turn on the real AI (optional)

1. Copy `backend/InterviewPrep.Api/appsettings.Development.json.example` to `appsettings.Development.json` in the same folder.
2. Paste your Gemini API key into it.
3. Restart the API. The badge in the top bar changes from **Demo AI** to **Gemini AI**.

`appsettings.Development.json` is git-ignored, so your key is never committed. You can also use an environment variable instead: `Gemini__ApiKey` (PowerShell: `$env:Gemini__ApiKey="..."`, bash: `export Gemini__ApiKey=...`).

The model name is configurable (`Gemini:Model` in `appsettings.json`, default `gemini-2.5-flash`). If Google retires that model, change it to a current Gemini model name.

## Project structure

```
backend/InterviewPrep.Api/
  Controllers/     Auth, Interviews, Dashboard, System (thin: validate, call services, return DTOs)
  Services/        TokenService (JWT) and Services/Ai/ (IAiService, Gemini, Mock, Resilient wrapper)
  Models/ Data/    EF Core entities and DbContext
  Dtos/            Request/response shapes (entities are never returned directly)
  Program.cs       DI, JWT, CORS, Swagger, error handling, pipeline order

frontend/src/app/
  core/            AuthService, HTTP interceptor, route guards, ApiService, helpers
  pages/           auth, start, interview, dashboard (each lazy-loaded)
```

## API overview

| Method | Route                                                | Auth | Purpose                                                                    |
| ------ | ---------------------------------------------------- | ---- | -------------------------------------------------------------------------- |
| POST   | `/api/auth/register`                                 | no   | Create account, returns JWT                                                |
| POST   | `/api/auth/login`                                    | no   | Log in, returns JWT                                                        |
| GET    | `/api/system/info`                                   | no   | Which AI is active (`gemini` or `demo`)                                    |
| POST   | `/api/interviews`                                    | yes  | Start an interview (AI generates questions); optional timer and follow-ups |
| GET    | `/api/interviews`                                    | yes  | Your interview history                                                     |
| GET    | `/api/interviews/{id}`                               | yes  | One interview with its questions                                           |
| DELETE | `/api/interviews/{id}`                               | yes  | Delete one of your interviews                                              |
| POST   | `/api/interviews/{id}/questions/{questionId}/answer` | yes  | Submit an answer, get score, feedback and maybe a follow-up question       |
| POST   | `/api/resume/interview`                              | yes  | Upload a resume (multipart form) and start an interview built from it      |
| GET    | `/api/profile`                                       | yes  | Your name, email and join date                                             |
| PUT    | `/api/profile`                                       | yes  | Change your name and optionally your password (returns a fresh token)      |
| GET    | `/api/dashboard`                                     | yes  | Aggregated stats, trend and weakest topics                                 |

## Push to GitHub

1. Create an **empty** repository on GitHub (no README, no .gitignore).
2. In the project root:

```bash
git init
git add .
git commit -m "Initial commit: AI interview prep platform"
git branch -M main
git remote add origin https://github.com/YOUR-USERNAME/YOUR-REPO.git
git push -u origin main
```

The included `.gitignore` keeps `node_modules`, build output, the SQLite file and your API key out of the repo. A GitHub Actions workflow (`.github/workflows/ci.yml`) builds and tests both apps on every push.

## Tests

```bash
cd frontend && npm test
```

## Ideas to extend it

- Move from `EnsureCreated()` to EF Core migrations and add xUnit tests for the controllers and `MockAiService`
- Rate-limit the AI endpoints per user
- An Admin role that manages a question bank
- Deploy: Angular to Vercel/Netlify, API to Render/Azure App Service (switch SQLite to PostgreSQL or SQL Server)

See [docs/INTERVIEW_NOTES.md](docs/INTERVIEW_NOTES.md) for a cheat sheet on explaining this project in an interview.

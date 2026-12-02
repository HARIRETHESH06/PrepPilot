using System.Text.RegularExpressions;

namespace InterviewPrep.Api.Services.Ai;

/// <summary>
/// Offline "demo" AI: a built-in question bank scored by keyword coverage.
/// It keeps the whole app usable with no API key and acts as a fallback if the real AI is down.
/// </summary>
public class MockAiService : IAiService
{
    public string Mode => "demo";

    private record Entry(string Text, string Topic, string[] Keywords, string Ideal);

    // ---------------------------------------------------------------- question banks

    private static readonly List<Entry> DotNet =
    [
        new("What is the difference between IEnumerable and IQueryable in C#?", "LINQ & Collections",
            ["deferred", "expression", "database", "memory", "provider", "sql"],
            "IEnumerable runs queries in memory using delegates, while IQueryable builds an expression tree that a query provider (like EF Core) translates to SQL so filtering happens in the database. Use IQueryable to avoid loading entire tables."),
        new("Explain the service lifetimes in ASP.NET Core dependency injection.", "Dependency Injection",
            ["transient", "scoped", "singleton", "request", "instance"],
            "Transient creates a new instance every time it is requested, Scoped creates one per HTTP request, and Singleton creates one for the whole application. Choose based on state and thread-safety; never inject a scoped service into a singleton."),
        new("What is middleware in ASP.NET Core and why does the order matter?", "ASP.NET Core Pipeline",
            ["pipeline", "request", "response", "next", "order", "authentication"],
            "Middleware are components in the request pipeline that can handle a request or pass it on by calling next. They run in the order registered, so for example authentication must come before authorization, and exception handling should be first."),
        new("Why should you avoid calling .Result or .Wait() on a Task, and what does async/await do instead?", "Async/Await",
            ["block", "thread", "deadlock", "asynchronous", "await", "task"],
            "Calling .Result blocks the calling thread and can deadlock in contexts with a synchronization context. async/await frees the thread while waiting for I/O and resumes when the work completes, improving scalability."),
        new("What is the N+1 query problem in Entity Framework Core and how do you avoid it?", "Entity Framework Core",
            ["include", "eager", "lazy", "query", "projection", "select"],
            "N+1 happens when you load a list (1 query) and then trigger an extra query per item to load related data. Avoid it with eager loading using Include, projecting only needed fields with Select, or explicit loading."),
        new("What is the difference between an abstract class and an interface?", "OOP Concepts",
            ["implementation", "multiple", "inherit", "contract", "state", "default"],
            "An interface defines a contract with no state and a class can implement many. An abstract class can hold state and shared implementation but a class can inherit only one. Use interfaces for capabilities, abstract classes for shared base behaviour."),
        new("How does JWT authentication work in a Web API?", "Authentication & Security",
            ["token", "signature", "header", "payload", "stateless", "bearer", "expire"],
            "After login the server issues a signed token with claims. The client sends it in the Authorization: Bearer header, and the server validates the signature, issuer and expiry without storing session state. Keep tokens short-lived and secrets safe."),
        new("What is the difference between value types and reference types in C#?", "C# Fundamentals",
            ["stack", "heap", "copy", "reference", "struct", "class"],
            "Value types (structs, ints) hold their data directly and are copied on assignment, while reference types (classes) hold a reference to an object on the heap, so assignment copies the reference. This affects equality, mutation and performance.")
    ];

    private static readonly List<Entry> Angular =
    [
        new("What is the difference between a component, a directive and a service in Angular?", "Angular Basics",
            ["template", "behavior", "logic", "inject", "reuse", "dom"],
            "A component controls a view with a template, a directive adds behaviour to existing DOM elements, and a service holds reusable logic or data shared through dependency injection."),
        new("What is change detection in Angular and when would you use OnPush?", "Change Detection",
            ["zone", "check", "onpush", "immutable", "input", "performance"],
            "Change detection updates the DOM when data changes. With OnPush a component is only checked when its inputs change by reference, an event fires, or a signal/observable it uses emits, which improves performance."),
        new("What is the difference between an Observable and a Promise?", "RxJS",
            ["lazy", "multiple", "cancel", "unsubscribe", "operators", "rxjs"],
            "A Promise handles one future value and runs eagerly. An Observable can emit many values over time, is lazy until subscribed, can be cancelled by unsubscribing, and supports RxJS operators."),
        new("Compare template-driven and reactive forms in Angular.", "Angular Forms",
            ["formgroup", "formcontrol", "validation", "template", "testable", "ngmodel"],
            "Template-driven forms rely on directives like ngModel and are quick for simple forms. Reactive forms define FormGroup/FormControl in code, so they are more explicit, scalable and easier to test and validate dynamically."),
        new("What are route guards and lazy loading, and why use them?", "Routing",
            ["canactivate", "authentication", "bundle", "module", "performance", "route"],
            "Guards like canActivate control access to routes, e.g. redirecting unauthenticated users. Lazy loading loads feature code only when its route is visited, reducing the initial bundle size."),
        new("What is an HTTP interceptor and what would you use one for?", "HTTP & Interceptors",
            ["request", "token", "header", "error", "global", "clone"],
            "An interceptor sits between the app and the HTTP call, letting you modify every request or response globally. Typical uses are attaching an auth token, handling errors centrally, and logging."),
        new("What are signals in Angular and how do they differ from RxJS observables?", "Signals",
            ["reactive", "synchronous", "value", "computed", "effect", "stream"],
            "Signals are reactive values that always hold a current value and notify dependents synchronously, with computed and effect for derived state and side effects. Observables model asynchronous streams over time; the two complement each other."),
        new("How does dependency injection work in Angular?", "Dependency Injection",
            ["injector", "provider", "providedin", "root", "constructor", "singleton"],
            "Angular's injector creates and supplies dependencies declared in constructors or with inject(). Services marked providedIn: 'root' are app-wide singletons, and providers can also be scoped to components or routes.")
    ];

    private static readonly List<Entry> General =
    [
        new("Tell me about yourself and why you are interested in this role.", "Behavioural",
            ["project", "learn", "skills", "interest", "experience", "goal"],
            "Give a short structured intro: your background, key skills and a project you are proud of, then connect them to why this role and company fit your goals."),
        new("Describe a challenging bug or problem you solved in a project.", "Behavioural",
            ["problem", "debug", "cause", "solution", "learned", "test"],
            "Use a clear structure: the situation, how you investigated (logs, debugging, reproducing), the root cause, the fix, and what you learned or changed to prevent it again."),
        new("How do you approach learning a new technology quickly?", "Behavioural",
            ["documentation", "practice", "project", "build", "tutorial", "learn"],
            "Start from official docs for the fundamentals, build a small hands-on project, read other people's code, and ask for feedback or review to confirm understanding."),
        new("Tell me about a time you disagreed with a teammate. How did you handle it?", "Behavioural",
            ["listen", "communicate", "team", "solution", "respect", "outcome"],
            "Show that you listened, kept it about the problem rather than the person, found common ground or a data-driven decision, and that the outcome improved the work or relationship."),
        new("What are your strengths and one area you are working to improve?", "Behavioural",
            ["strength", "improve", "example", "feedback", "learning", "working"],
            "Name a real strength with a concrete example, then an honest weakness along with the specific steps you are taking to improve it.")
    ];

    private static readonly Entry ProjectQuestion = new(
        "Walk me through the project on your resume that you are most proud of. What was your role, which technologies did you use and what challenges did you face?",
        "Projects",
        ["role", "technology", "challenge", "team", "result", "learned", "problem"],
        "Pick one project and explain the goal, your specific role, the technologies and why you chose them, one real challenge and how you solved it, and the result or what you learned.");

    // Extra skill banks. Only used when a resume mentions the skill.
    private static readonly Dictionary<string, List<Entry>> SkillBanks = new()
    {
        ["sql"] =
        [
            new("What is the difference between INNER JOIN and LEFT JOIN, and when would you use each?", "SQL",
                ["matching", "rows", "null", "left", "right", "table"],
                "INNER JOIN returns only rows with a match in both tables. LEFT JOIN returns every row from the left table and fills columns from the right table with NULL where there is no match. Use LEFT JOIN when you must keep rows even without related data."),
            new("What is an index in a database and what is the trade-off of adding many indexes?", "SQL",
                ["fast", "lookup", "query", "write", "insert", "storage", "slow"],
                "An index is a data structure (often a B-tree) that speeds up lookups and sorting on a column. The trade-off is extra storage and slower inserts, updates and deletes because every index must be maintained.")
        ],
        ["javascript"] =
        [
            new("What is the difference between var, let and const in JavaScript?", "JavaScript",
                ["scope", "block", "function", "hoisting", "reassign", "immutable"],
                "var is function-scoped and hoisted, let and const are block-scoped. const cannot be reassigned (though objects it points to can still be mutated). Prefer const by default, let when reassigning, and avoid var."),
            new("Explain closures in JavaScript with a short example.", "JavaScript",
                ["function", "scope", "variable", "outer", "remember", "inner"],
                "A closure is an inner function that keeps access to variables of its outer function even after the outer function has finished. Example: a counter factory that returns a function which increments a private count variable.")
        ],
        ["react"] =
        [
            new("What are React hooks and why were they introduced?", "React",
                ["state", "usestate", "useeffect", "function", "component", "lifecycle"],
                "Hooks like useState and useEffect let function components hold state and run side effects, replacing most class component lifecycle code. They make logic reusable through custom hooks and reduce boilerplate."),
            new("What is the virtual DOM in React and why does it help?", "React",
                ["diff", "update", "render", "dom", "efficient", "reconciliation"],
                "React keeps a lightweight in-memory copy of the DOM, compares it with the previous version (diffing/reconciliation) and applies only the minimal real DOM changes, which keeps updates efficient.")
        ],
        ["python"] =
        [
            new("What is the difference between a list and a tuple in Python?", "Python",
                ["mutable", "immutable", "change", "hashable", "performance", "sequence"],
                "Lists are mutable and can be changed after creation, tuples are immutable. Because tuples are immutable (and hashable when their items are) they can be dictionary keys and are slightly lighter."),
            new("What are Python decorators and when would you use one?", "Python",
                ["function", "wrap", "behavior", "logging", "argument", "modify"],
                "A decorator is a function that wraps another function to add behaviour without changing its code, for example logging, timing, caching or access checks, applied with the @decorator syntax.")
        ],
        ["java"] =
        [
            new("What is the difference between an interface and an abstract class in Java?", "Java",
                ["implement", "extend", "multiple", "default", "state", "abstract"],
                "A class can implement many interfaces but extend only one class. Abstract classes can hold state and constructors; interfaces define contracts (with default methods). Use interfaces for capabilities and abstract classes for shared base behaviour."),
            new("How does garbage collection work in Java at a high level?", "Java",
                ["heap", "unreachable", "memory", "reference", "generation", "jvm"],
                "The JVM automatically frees heap memory of objects that are no longer reachable from any reference. Generational collectors separate young and old objects because most objects die young, which makes collection efficient.")
        ],
        ["git"] =
        [
            new("What is the difference between git merge and git rebase?", "Git",
                ["history", "commit", "branch", "linear", "conflict", "merge"],
                "Merge combines branches and keeps history as it happened with a merge commit. Rebase replays your commits on top of another branch to create a linear history. Do not rebase commits that are already shared with others."),
            new("How would you resolve a merge conflict?", "Git",
                ["conflict", "markers", "edit", "commit", "resolve", "test"],
                "Open the conflicting files, review the conflict markers, decide what the final code should be, remove the markers, test, then stage and commit the resolution.")
        ],
        ["rest"] =
        [
            new("What makes an API RESTful, and which HTTP methods and status codes would you use for CRUD?", "REST APIs",
                ["get", "post", "put", "delete", "status", "resource", "stateless"],
                "REST models resources with URLs and uses HTTP methods: GET to read, POST to create, PUT/PATCH to update and DELETE to remove, and it is stateless. Use meaningful status codes such as 200, 201, 204, 400, 401, 404 and 500."),
            new("What is the difference between PUT and PATCH?", "REST APIs",
                ["replace", "partial", "idempotent", "update", "entire", "resource"],
                "PUT replaces the entire resource and is idempotent, while PATCH applies a partial update to only the fields sent.")
        ]
    };

    // Which skill bank (or core bank) each resume keyword pattern should unlock.
    private static readonly (string Key, Regex Pattern)[] ResumeSignals =
    [
        ("dotnet", new Regex(@"\.net|dotnet|c#|asp\.net|entity framework", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("angular", new Regex(@"angular|typescript|rxjs", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("sql", new Regex(@"\bsql\b|mysql|postgres|sql server", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("javascript", new Regex(@"javascript|node\.?js|\bjs\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("react", new Regex(@"\breact", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("python", new Regex(@"python|django|flask", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("java", new Regex(@"\bjava\b|spring boot", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("git", new Regex(@"\bgit\b|github", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
        ("rest", new Regex(@"rest api|restful|web api", RegexOptions.IgnoreCase | RegexOptions.Compiled)),
    ];

    private static readonly IEnumerable<Entry> AllEntries =
        DotNet.Concat(Angular).Concat(General).Concat(SkillBanks.Values.SelectMany(x => x)).Append(ProjectQuestion).ToList();

    // Follow-up questions made by this class carry the missed keyword in quotes, so we can score the reply later.
    private static readonly Regex FollowUpKeyword =
        new("^Follow-up: .*?\"(?<kw>[^\"]+)\"", RegexOptions.Compiled | RegexOptions.Singleline);

    // ---------------------------------------------------------------- questions

    public Task<List<GeneratedQuestion>> GenerateQuestionsAsync(string role, string level, int count, CancellationToken ct)
    {
        var r = role.ToLowerInvariant();
        List<Entry> primary =
            r.Contains("angular") || r.Contains("front") || r.Contains("typescript") ? Angular :
            r.Contains(".net") || r.Contains("dotnet") || r.Contains("c#") || r.Contains("asp") || r.Contains("back") ? DotNet :
            General;

        // A "role" can also be a topic coming from the weak-topics list (e.g. "RxJS", "SQL"). Prefer matching questions.
        var topicMatches = AllEntries
            .Where(e => e.Topic.Equals(role.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(_ => Random.Shared.Next());

        var questions = topicMatches
            .Concat(primary.OrderBy(_ => Random.Shared.Next()))
            .Concat(General.OrderBy(_ => Random.Shared.Next()))
            .DistinctBy(e => e.Text)
            .Take(count)
            .Select(e => new GeneratedQuestion(e.Text, e.Topic))
            .ToList();

        return Task.FromResult(questions);
    }

    public Task<List<GeneratedQuestion>> GenerateResumeQuestionsAsync(string resumeText, string level, int count, CancellationToken ct)
    {
        var found = ResumeSignals.Where(s => s.Pattern.IsMatch(resumeText)).Select(s => s.Key).ToList();

        // One question about a project first, then a round-robin across the skills the resume mentions.
        var pools = new List<Queue<Entry>>();
        foreach (var key in found)
        {
            var bank = key switch
            {
                "dotnet" => DotNet,
                "angular" => Angular,
                _ => SkillBanks[key]
            };
            pools.Add(new Queue<Entry>(bank.OrderBy(_ => Random.Shared.Next())));
        }

        var picked = new List<Entry> { ProjectQuestion };
        while (picked.Count < count && pools.Any(p => p.Count > 0))
        {
            foreach (var pool in pools)
            {
                if (picked.Count >= count) break;
                if (pool.Count > 0) picked.Add(pool.Dequeue());
            }
        }

        // Resume mentioned no known skills (or few): fill the rest with behavioural questions.
        foreach (var e in General.OrderBy(_ => Random.Shared.Next()))
        {
            if (picked.Count >= count) break;
            picked.Add(e);
        }

        return Task.FromResult(picked.Select(e => new GeneratedQuestion(e.Text, e.Topic)).ToList());
    }

    // ---------------------------------------------------------------- evaluation

    public Task<AnswerEvaluation> EvaluateAnswerAsync(
        string role, string level, string question, string answer, CancellationToken ct)
    {
        var words = answer.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

        // A follow-up created by this demo AI: score on whether the missed concept is now explained.
        var follow = FollowUpKeyword.Match(question);
        if (follow.Success)
        {
            var kw = follow.Groups["kw"].Value;
            var mentioned = answer.Contains(kw, StringComparison.OrdinalIgnoreCase);
            var hasExample = answer.Contains("example", StringComparison.OrdinalIgnoreCase)
                             || answer.Contains("for instance", StringComparison.OrdinalIgnoreCase);

            var s = mentioned ? (words >= 25 ? 8 : words >= 12 ? 6 : 4) : (words >= 12 ? 2 : 1);
            if (mentioned && hasExample) s += 2;

            var fb = mentioned
                ? $"You addressed \"{kw}\". " + (hasExample ? "Nice use of an example." : "Adding a short example would make it stronger.")
                : $"You didn't explain \"{kw}\" in your reply. Make sure to define it and tie it back to the original question.";

            return Task.FromResult(new AnswerEvaluation(
                Math.Clamp(s, 0, 10),
                fb + " (Demo mode checks for the concept and detail; Gemini mode judges the actual meaning.)",
                $"Explain what \"{kw}\" means in your own words, link it back to the original question, then give one short real-world example."));
        }

        if (question.StartsWith("Follow-up:", StringComparison.Ordinal))
        {
            var reasoning = new[] { "because", "example", "trade", "instead", "so that" }
                .Count(w => answer.Contains(w, StringComparison.OrdinalIgnoreCase));
            var s = (words < 10 ? 2 : words < 30 ? 5 : 7) + Math.Min(reasoning, 2);

            return Task.FromResult(new AnswerEvaluation(
                Math.Clamp(s, 0, 10),
                "Demo mode scores this follow-up on detail and on whether you explain your reasoning. Add a Gemini API key for real feedback.",
                "A strong answer names a concrete situation, explains why you chose that approach, and mentions at least one trade-off."));
        }

        var entry = AllEntries.FirstOrDefault(e => e.Text == question);

        // Question not in our bank (e.g. it came from the real AI): score on effort only.
        if (entry is null)
        {
            var score = words < 10 ? 2 : words < 30 ? 5 : 7;
            return Task.FromResult(new AnswerEvaluation(
                score,
                "Demo mode can't judge this question's content, so this score only reflects answer length and effort. Add a Gemini API key for real AI feedback.",
                "Add a Gemini API key on the server to see an AI-written ideal answer."));
        }

        var hit = entry.Keywords.Where(k => answer.Contains(k, StringComparison.OrdinalIgnoreCase)).ToList();
        var missed = entry.Keywords.Except(hit).ToList();
        var ratio = (double)hit.Count / entry.Keywords.Length;

        var raw = (int)Math.Round(ratio * 8) + (words >= 40 ? 2 : words >= 20 ? 1 : 0);
        if (words < 10) raw = Math.Min(raw, 3);
        var finalScore = Math.Clamp(raw, 0, 10);

        var feedback = hit.Count == 0
            ? "Your answer didn't touch the main ideas for this question. "
            : $"Good, you covered: {string.Join(", ", hit)}. ";
        if (missed.Count > 0)
            feedback += $"Try to also mention: {string.Join(", ", missed)}. ";
        if (words < 20)
            feedback += "Add more detail and an example to make the answer stronger.";

        return Task.FromResult(new AnswerEvaluation(finalScore, feedback.Trim(), entry.Ideal));
    }

    // ---------------------------------------------------------------- follow-ups

    public Task<string?> GenerateFollowUpAsync(
        string role, string level, string question, string answer, CancellationToken ct)
    {
        var entry = AllEntries.FirstOrDefault(e => e.Text == question);

        string? followUp;
        if (entry is null)
        {
            // Not one of our bank questions (e.g. a follow-up itself): no follow-up.
            followUp = null;
        }
        else
        {
            // Probe the first important concept the answer did not mention.
            var missed = entry.Keywords
                .FirstOrDefault(k => !answer.Contains(k, StringComparison.OrdinalIgnoreCase));

            followUp = missed is not null
                ? $"Follow-up: In your answer I didn't hear \"{missed}\". Can you explain what it means here, with a short example?"
                : "Follow-up: Can you describe a real project situation where you would apply this, and what trade-offs you would consider?";
        }

        return Task.FromResult(followUp);
    }
}

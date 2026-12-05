# QuizAppRC1 — Design (how & why)

Companion to `AGENTS.md` (what & rules). Each section is a decision and the reason behind it.
All decisions below were settled in Phase 0 (analysis) — see `AGENTS.md` §0.

---

## 1. Shape of the solution

```
QuizAppRC1/
├─ server/
│  ├─ QuizApp.slnx            # .NET solution: API + tests
│  ├─ QuizApp.Api/            # ASP.NET Core 8 minimal API + notification worker
│  └─ QuizApp.Api.Tests/      # xUnit
└─ client/                    # Angular 21 SPA  (next milestone — not RC1)
```

**Why one solution, two projects:** the API and its tests must build and run together
(`dotnet test` at solution level); Angular is a separate toolchain and stays out of the .NET
build graph.

**Why the API only in RC1:** the backend rules (key containment, atomic completion, async
notification) are the risky part and they are fully verifiable through the API and Swagger; the
client is mechanical once the contract is stable.

---

## 2. Persistence: EF Core + SQLite

`Microsoft.EntityFrameworkCore.Sqlite` **9.0.23** — pinned because EF 10/11 require .NET 10/11 and
the API targets `net8.0` (see `AGENTS.md`).

**Why EF Core:** entities map 1:1 to the persistence list in `AGENTS.md` §4, the model is small
enough to live in a single context, and the test project swaps the provider for
`Microsoft.EntityFrameworkCore.InMemory` (9.0.23) to run without touching disk.

**Why SQLite:** zero-setup single-file local database (`server/QuizApp.Api/quizapp.db`); moving to
SQL Server later means swapping the provider only.

**Schema decisions:**

- `Option.IsCorrect` lives on the entity and is the single source of truth for the answer key.
- `Attempt` stores the **derived** result (score correct/total, percentage, performance message) so
  history stays stable even if the scoring rules change later.
- `AnswerSubmission.IsCorrect` is a snapshot of the outcome at submission time.
- `Notification` is a **separate entity**, not a column on `Attempt`, because it needs retry count,
  last error and its own lifecycle.
- `User.Username` is unique; `User.Email` stores the contact address used by the notification.
- `int` primary keys — Phase 1's `ScoringQuestion` / `ScoredQuestion` records are keyed by `int`.
- `Attempt` has no status enum: `CompletedAt == null` means the attempt was never finished.
- `Attempt.Email` is a snapshot of the address used when the attempt started, so a pending
  notification always goes to that address even if the user later changes it.
- `Attempt.ScoreTotal` is the quiz's question count — unanswered questions produce no
  `AnswerSubmission` row, so the row count is not the total.
- `Notification.AttemptId` is unique: one notification per attempt, which is what stops a
  re-submitted attempt from sending a second email (R4/R7).

**Schema creation:** `EnsureCreated()` plus an idempotent seed step — **no EF migrations**. The
database is a throwaway local file, so a schema change means deleting `quizapp.db` and letting it
rebuild. Migrations would add files, a tool dependency and a "model changed but no migration"
failure mode for no benefit at this size. `SeedData.ApplyAsync(db)` is invoked at startup and by
the tests, so there is exactly one implementation of the seed.

---

## 3. DTO boundary — where the answer key is stopped

- Entities (`Option.IsCorrect`) hold the key. **DTOs never do.**
- `QuizDetailResponse` / `QuestionResponse` / `OptionResponse` carry only `Id`, `Text`, `Position`.
- Scoring receives the entity graph and reads `IsCorrect` there — never a client DTO.

**Why:** one hard boundary that cannot be bypassed by accident. If `IsCorrect` sits on a DTO it
leaks through Swagger, `GET` handlers, logs and `ProblemDetails` the first time someone maps a new
endpoint. With `WithOpenApi()` + Swagger UI the leak would be visible immediately — another reason
the read DTOs stay key-free.

**Anti-pattern to avoid:** returning entities as payloads. Always map to DTOs.

---

## 4. Domain logic as pure functions

Two collaborators with no EF, no HTTP, no clock dependency:

- `QuizScorer` → per-question correctness, total correct, total questions, percentage.
- `PerformanceMessageFactory` → short message for a percentage.

**Scoring rules:** one correct option per question, all questions equally weighted,
`percentage = round(correct / total × 100)`.

**Performance bands** (applied to the rounded percentage):

| Percentage | Message |
|---|---|
| ≥ 90 | Excellent! |
| 70 – 89 | Great! |
| 50 – 69 | Passed |
| < 50 | Needs work |

**Why:** these hold the rules the tests care about; keeping them free of I/O makes them trivially
unit-testable and reusable from both the HTTP endpoint and the notification worker.

---

## 5. API surface (minimal APIs)

Identity travels in the request body (no auth in RC1), so the user is a request payload, not a
token claim.

| Method & path | Purpose | Notes |
|---|---|---|
| `GET /api/quizzes` | list quizzes | no answer key |
| `GET /api/quizzes/{id}` | quiz + questions + options | **no answer key** |
| `POST /api/quizzes/{id}/attempts` | start an attempt | body: `{ username, email }` |
| `POST /api/attempts/{id}/answers` | submit all answers → full result | body: `{ answers: [{ questionId, selectedOptionId }] }` |
| `GET /api/users/{username}/attempts` | attempt history | newest first |
| `GET /api/attempts/{id}` | attempt detail + results | |
| `GET /api/users/{username}/stats` | total attempts, average score/percentage | |

**Why minimal APIs:** the project already targets .NET 8 with the minimal template; adding
controllers now would mix two styles for no gain.

**Why the submit endpoint returns everything:** the learner needs the breakdown and the performance
message immediately; the email is a follow-up copy, not the channel for the result.

---

## 6. Asynchronous email: transactional outbox + `Channel<T>` + `BackgroundService`

The flow — the core of this design:

1. `POST /api/attempts/{id}/answers` scores the attempt and opens **one EF transaction**:
   - update `Attempt` (completed, score, percentage, performance message),
   - insert the `AnswerSubmission` rows,
   - insert a `Notification` row with `Status = Pending`.

   The commit makes attempt + answers + notification record exist together.
2. **After** the commit, the handler writes the notification id into a `Channel<long>`.
3. `NotificationWorker : BackgroundService` reads ids from the channel, loads notification + attempt
   + user, renders the email and calls `IEmailSender.SendAsync(...)`.
4. Success → `Status = Sent`, `SentAt = now`. Failure → increment `RetryCount`, retry up to **3
   times** with a short delay; after the last failure → `Status = Failed` + `LastError`.

**Why an outbox row *and* a channel:** the DB row is the durable source of truth (audit,
`Pending/Sent/Failed` status — exactly what `AGENTS.md` R5 requires); the channel is only the
*wake-up signal* that makes delivery immediate instead of polling. Channel-only would lose
notifications on crash; DB-only would add latency.

**Restart safety:** on startup the worker sweeps rows still `Pending` (or `Failed` below the retry
budget) and re-enqueues them — the channel is a cache, the table is the truth.

**Why `BackgroundService`:** it comes with the generic host — DI, lifetime, graceful shutdown and
channel draining on `StopAsync` — with no extra hosting package.

**Mock email:** `IEmailSender` + `MockEmailSender` (writes the rendered email to the logger and
keeps the payload for assertions). A real provider later = new implementation, no changes to the
workflow. **The request path never awaits the email.**

**Failure semantics:** an email failure is a *business* failure recorded on the notification, not a
request failure. The submit endpoint returns the full result either way.

---

## 7. Identity without auth

`username` + `email` arrive with the start-attempt request. The service resolves (or creates) the
`User` by unique username and keeps the latest email on the attempt.

**Why it is safe enough for RC1:** the app has no sensitive data and the notification target is a
mock. The cost of real auth (login endpoint, token storage in the client, user management) buys
nothing yet, and the API surface is designed so that adding auth later means replacing the request
payload with a token claim — the entity model does not change.

---

## 8. Seed data (2 quizzes × 5 questions)

- The content itself is specified in `AGENTS.md` §7 (10 questions with options, key and explanation).
- The seed is the **only** catalogue source in RC1 — quiz authoring (QZ-3) is deferred, so no runtime
  path accepts an answer key.
- Mechanism: one `seed.json` + an idempotent `SeedData.ApplyAsync(db)` (called at startup and by the
  tests). The key stays in the seed file, never in a DTO.
- Topics chosen: RAG, hallucination mitigation, RAG vs fine-tuning, agent loops, temperature;
  evals, regression testing, prompt injection, tool-permission hardening, token-based pricing.

---

## 9. Test strategy

| Test | Level | Tooling |
|---|---|---|
| Scoring logic | unit, no I/O | xUnit, plain objects |
| Performance message | unit, no I/O | xUnit (band boundaries included) |
| Answer-key containment | integration | assert the serialized quiz JSON has no `isCorrect` key |
| Attempt + submit + result | integration | EF InMemory + `WebApplicationFactory` |
| Async workflow | integration | fake `IEmailSender` that throws → assert the attempt still completed and the notification ends `Failed` after 3 tries |
| Notification recovery | integration | seed a `Pending` row, start the worker, assert it is picked up |

**Why EF InMemory for tests:** fast and no file locks (SQLite locks the file, which conflicts with
parallel test runs). Provider-specific behaviour (unique/FK constraints) gets a couple of
SQLite-backed tests if needed. The InMemory provider cannot apply migrations, which is why the
prototype creates the schema with `EnsureCreated()` and applies the seed through
`SeedData.ApplyAsync(db)`; the schema-and-seed check against real SQLite is done by running the API.

---

## 10. Next milestone — Angular client (not RC1)

Prep notes, to avoid surprises when the client work starts:

- Zoneless app (no zone.js) → state with **signals**; `app.config.ts` needs `provideHttpClient()`
  before the first API call (see `AGENTS.md`).
- Dev proxy `/api` → `http://localhost:5010` (`client/proxy.conf.json` + `angular.json`).
- The client never receives `IsCorrect` before submission; the breakdown comes from the server.
- Pages to build: quiz list → quiz detail/start → answer sheet → results → history + stats.
- Quiz authoring (QZ-3) returns with the next milestone.

---

## 11. Trade-offs accepted

| Decision | Trade-off |
|---|---|
| In-process worker + channel | simplest possible, no broker; delivery requires the API process up |
| DB outbox row | one extra table and a startup sweep, but no lost notifications and real status tracking |
| Mock email sender | no real delivery in RC1, but the swap point is defined |
| EF InMemory in tests | fast, but not identical to SQLite (no FK/unique enforcement) |
| Equal-weight scoring | simple; partial credit later = new rule + new tests |
| No auth in RC1 | anyone can post as any username; acceptable because there is no sensitive data yet |

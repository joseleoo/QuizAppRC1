# QuizAppRC1 — Plan (when & which order)

Order is the point of this document: every step is small, verifiable, and leaves the tree green.
Each step is expected to be **iterated** (implement → verify → review → adjust → re-verify →
commit) before the next one starts.

---

## Phase 0 — Analysis (current stage)

- [x] Requirements captured in `AGENTS.md` (what & rules).
- [x] Technical decisions captured in `design.md` (how & why).
- [x] Seed content drafted: 2 quizzes × 5 questions (`AGENTS.md` §7).
- [x] Open questions answered — decisions frozen in `AGENTS.md` §0.
- [x] Move the specification documents into the repository root (`AGENTS.md`, `design.md`, `plan.md`).

**Settled decisions:** no auth (username + email per request) · one batch submission · one correct
option, equal weight · 4 performance bands · DB outbox + `Channel<T>` + startup recovery ·
API + Swagger only for RC1 (Angular client is the next milestone) · open authoring endpoint.

---

## Phase 1 — Tests first: the pure domain rules

**Why this comes first:** scoring and the performance message are deterministic, need no database,
HTTP or clock, and every later step depends on them. Pinning the rules before infrastructure exists
means the riskiest logic is validated with the cheapest possible feedback loop.

1. [x] `QuizScorer` tests — one correct option → correct; wrong option → incorrect; mixed set →
   total/total/percentage; rounding rule (away from zero).
2. [x] `PerformanceMessageFactory` tests — band boundaries (100, 90, 89, 70, 69, 50, 49, 0) → exact
   message; one message per band; message varies with the score.
3. [x] Implement `QuizScorer` + `PerformanceMessageFactory` until green.
   - [x] Review pass: cut `IQuizScorer` and `IPerformanceMessageFactory` (one implementation each,
     no consumer) and the dead `Math.Clamp` + its test; added
     `Score_keeps_the_selected_option_id_when_the_answer_is_wrong` and
     `ScoreToPerformanceMessageTests.The_scored_percentage_drives_the_performance_message`.

**Result:** `server/QuizApp.Api/Domain/{QuizScorer,PerformanceMessageFactory}.cs` and
`server/QuizApp.Api.Tests/Domain/` — **19/19 green** via `cd server && dotnet test` (no DB, no
HTTP), commit `8a8963e`.

---

## Phase 2 — Persistence

4. [x] Entities (7, one per item in `AGENTS.md` §4): `Quiz`, `Question`, `Option`, `User`, `Attempt`,
   `AnswerSubmission`, `Notification`. `int` PKs — Phase 1's records use `int` ids.
   `Attempt` holds StartedAt/CompletedAt (null ⇒ not finished; no Status enum), ScoreCorrect,
   ScoreTotal, Percentage, PerformanceMessage and an Email snapshot (the notification goes to the
   address used when the attempt started). `Question` holds Explanation; `Option` holds IsCorrect.
5. [x] `AppDbContext` + configuration: relations, required fields, `User.Username` unique,
   `Notification.AttemptId` unique (one notification per attempt), `MaxLength` only on Title /
   Username / Email. No other indexes — EF creates FK indexes by convention.
6. [x] Schema + seed: `EnsureCreated()` at startup plus an idempotent `SeedData.ApplyAsync(db)` fed by
   one `seed.json` (content of `AGENTS.md` §7). No migrations.
7. [x] Invariants to assert: each seeded question has exactly one correct option; `Attempt.ScoreTotal`
   equals the quiz's question count, not the number of answer rows.

**Result:** `server/QuizApp.Api/Data/` — entities in `Data/Entities/`, `AppDbContext`, `SeedData` and
the embedded `seed.json` — **25/25 tests green** (`cd server && dotnet test`): seed counts,
idempotency, the one-correct-option invariant, both unique indexes, the ScoreTotal rule, plus one
SQLite-backed test against a temporary file. Verified by running the API against SQLite:
`server/QuizApp.Api/quizapp.db` holds the schema and the seed (the write-ahead log is checkpointed
back into the file) and a second startup does not duplicate the seed.

---

## Phase 3 — Read endpoints (no answer key)

8. [x] `GET /api/quizzes` (Id, Title, QuestionCount — ordered by Title) and `GET /api/quizzes/{id}`
   (Id, Title, Description, questions and options ordered by `Position`). Unknown id → 404.
   No pagination, no filters, no dynamic sorting in RC1.
9. [x] Key-free DTOs: the question DTO carries Id, Text, Position and its options — **not**
   `Explanation`, which leaks the answer as much as `IsCorrect` (R1/R2). The endpoint queries
   `AppDbContext` directly: no repository, no service layer, no AutoMapper. The containment test
   fetches a quiz through `QuizApiFactory` and asserts the payload has no `isCorrect` key and no
   explanation text.

**Result:** `server/QuizApp.Api/Contracts/QuizResponses.cs` (key-free DTOs) and
`server/QuizApp.Api/Endpoints/QuizEndpoints.cs` (the two endpoints, queried straight from
`AppDbContext`) — **30/30 tests green**. Verified against the running API: the catalogue lists the
2 seeded quizzes with their question count, a quiz detail carries no `isCorrect`, no `explanation`
and no seeded explanation text, an unknown id returns 404, and the generated OpenAPI document is
key-free too.

---

## Phase 4 — Attempts and scoring

10. `POST /api/quizzes/{id}/attempts` (start, body `{ username, email }`) and
    `POST /api/attempts/{id}/answers` (batch submit).
11. Persist attempt + `AnswerSubmission` rows + score + percentage + performance message; return the
    result DTO (overall score + per-question breakdown with correctness and explanations).
12. Retake creates a new attempt; previous attempts untouched (test asserts history grows).

**Verification:** integration tests for submit, result shape and retake + Swagger walkthrough.

---

## Phase 5 — Async notification

13. `Notification` entity + `IEmailSender` + `MockEmailSender` (logs the rendered email).
14. Submit handler writes `Notification(Pending)` **inside the same transaction** and enqueues the
    id into `Channel<long>` after the commit.
15. `NotificationWorker : BackgroundService`: consume → send → `Sent`/`Failed`, 3 retries.
16. Startup recovery sweep for pending notifications.
17. Tests: send succeeds → `Sent`; send throws → the attempt still completed, the result was still
    returned, the notification ends `Failed` after 3 tries with `RetryCount`/`LastError` recorded.

**Verification:** `dotnet test` (async workflow test) + a manual run with a throwing sender.

---

## Phase 6 — Progress endpoints

18. `GET /api/users/{username}/attempts`, `GET /api/attempts/{id}`, `GET /api/users/{username}/stats`
    (total attempts, average score/percentage).

**Verification:** integration tests against seeded attempts + Swagger walkthrough.

---

## Phase 7 — RC1 close-out

19. Update `AGENTS.md` / `design.md` if the implementation drifted; refresh `README.md`.
20. Full verification: `cd server && dotnet test` + a manual end-to-end pass through Swagger
    (browse → create quiz → attempt → submit → result → email log → history → stats).
21. Commit + push; tag the release candidate.

---

## Next milestone (not RC1) — Angular client

22. `provideHttpClient()` + API service + key-free models.
23. Quiz list → quiz detail → start → answer sheet → results (breakdown + performance message) →
    my attempts + stats.
24. Proxy wiring check (`client/angular.json` + `client/proxy.conf.json`) and `npm run build`.

---

## Dependency map

```
Phase 1 (pure rules)   → no dependencies
Phase 2 (persistence)  → independent of Phase 1
Phase 3 (read APIs)    → Phase 2
Phase 4 (attempts)     → Phase 1 + Phase 2
Phase 5 (notification) → Phase 4
Phase 6 (progress)     → Phase 4
Phase 7 (RC1 close)    → all
Next milestone (client)→ Phase 3 + Phase 4
```

---

## Iteration loop per step

Implement → run the step's focused verification → review the diff → adjust → re-verify → commit.
A step is "done" only when its verification passes and the diff is fully understood. The
`.chat-history/log.md` protocol keeps a record of each iteration.

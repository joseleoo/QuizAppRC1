# AGENTS.md

How to work in this repo **and** what the app is and which rules it must never break.
Every command below was executed and verified; the README is not always in sync with what
actually works.

| Document | Answers |
|---|---|
| `AGENTS.md` (this file) | how to work here (unnumbered sections) · what & rules (§0–§9) |
| `design.md` | how & why — the technical decisions and the reason behind each one |
| `plan.md` | when & which order — the phases and how each one is verified |

Read `design.md` and `plan.md` before changing behaviour, and **§3 (hard rules)** before touching
anything that sends quiz content to a client.

---

## Layout

Two independent apps, no root-level build:

- `server/` — .NET 8 solution. `QuizApp.slnx` (new XML format, there is no `.sln`),
  `QuizApp.Api` (minimal API), `QuizApp.Api.Tests` (xUnit).
- `client/` — Angular 21 SPA.

---

## Commands

| Task | Command |
|---|---|
| Run API | `dotnet run --project server/QuizApp.Api` → http://localhost:5010 |
| Run tests | `cd server && dotnet test` |
| Single test | `cd server && dotnet test --filter FullyQualifiedName~SeedDataTests` |
| Run client | `cd client && npm start` → http://localhost:4200 |
| Build client | `cd client && npm run build` |

Commands that do **not** work (don't guess them):

- `cd server && dotnet run` → "Couldn't find a project to run"; there is no `.csproj` in `server/`.
- `dotnet test` from the repo root → MSB1003; there is no solution at the root.
- `npm test` in `client/` → "Cannot determine project or target"; `angular.json` has no `test` target.

HTTP-level tests boot the real API through `server/QuizApp.Api.Tests/QuizApiFactory.cs`, which
overrides **only** the connection string so the test runs against a temporary SQLite file. Don't
swap the EF provider inside the test host — registering a second provider makes EF fail with
"Only a single database provider can be registered".

---

## Toolchain constraints

- Angular is pinned to **21.x** because the installed Node is 22.21.0 and Angular CLI 22 hard-fails
  below Node 22.22.3 (`npx @angular/cli@latest` aborts). Don't upgrade the CLI until Node is upgraded.
- EF Core is pinned to **9.0.23**, the newest line that targets `net8.0` (EF 10/11 need .NET 10/11).
  `dotnet add package Microsoft.EntityFrameworkCore.Sqlite` without `--version 9.0.23` pulls an
  incompatible major and breaks the build.
- Installed SDKs are 9.0.305/9.0.306 and 11.0.100, and the default CLI resolves to 11.x — so
  `dotnet new webapi` targets `net11.0` unless you pass `-f net8.0`. `dotnet new sln` emits `.slnx`.
- `dotnet-ef` comes from the **local** tool manifest `dotnet-tools.json`, pinned to 9.0.23 to match
  the EF Core version. Run `dotnet tool restore` once after cloning; `dotnet ef` then works from the
  repo root. Migrations are not used by the prototype, so this is only needed if you add one.

---

## API side

- Persistence: EF Core + SQLite through `AppDbContext` (`server/QuizApp.Api/Data/AppDbContext.cs`) —
  7 entities in `Data/Entities/` (Quiz, Question, Option, User, Attempt, AnswerSubmission,
  Notification) with `int` keys.
- The database is created by `EnsureCreated()` at startup — **EF migrations are deliberately not
  used** in this prototype (`plan.md` Phase 2): a schema change means deleting the DB file. Don't
  "fix" the missing migrations. The file lands in `server/QuizApp.Api/quizapp.db` (gitignored) even
  when the API is launched from the repo root.
- The seed content is an embedded resource (`Data/seed.json`) applied idempotently at startup by
  `SeedData.ApplyAsync(db)`; the write-ahead log is checkpointed back into the `.db` file, so
  `quizapp.db` always holds the schema and the seed on its own.
- `Program.cs` ends with `public partial class Program;` — required for `WebApplicationFactory`
  integration tests. Don't remove it.
- Endpoints live in `server/QuizApp.Api/Endpoints/` as extension methods (`MapQuizEndpoints`) and the
  response DTOs in `server/QuizApp.Api/Contracts/`. The DTOs are the answer-key boundary: they never
  carry `IsCorrect` or `Explanation`.
- Swagger is Swashbuckle **7.3.2** mapped only in Development (`AddSwaggerGen` / `UseSwaggerUI`). Stay
  on 7.x: the 6.x line emits OpenAPI **3.0.4**, which the bundled swagger-ui rejects with *"does not
  specify a valid version field"* (it only accepts 3.0.n). For the same reason
  `Microsoft.AspNetCore.OpenApi` is **not** referenced — it pins Microsoft.OpenApi 1.6.31, the
  package that emits 3.0.4.
- Dev proxy: `/api/*` → http://localhost:5010 is defined in `client/proxy.conf.json` **and** wired
  through `serve.options.proxyConfig` in `client/angular.json`. Change both if the API port moves.

---

## Client side

- **Zoneless**: `zone.js` is not a dependency and `app.config.ts` has no zone provider. Use signals
  for reactive state; RxJS-only state will not trigger change detection.
- `app.config.ts` does **not** provide `HttpClient` — add `provideHttpClient()` before the first API call.
- Angular 21 file naming: `src/app/app.ts` (no `.component` suffix). `ng generate component foo`
  produces `foo.ts`/`foo.html`/`foo.css`.
- `skipTests: true` is set for every schematic in `angular.json`, so generated components ship
  without spec files.
- Prettier is a devDependency (`.prettierrc`: printWidth 100, singleQuote) but the tree is **not**
  prettier-clean — `npx prettier --check .` reports 20 failing files — and there is no format or lint
  script. Don't reformat files you didn't touch; match the surrounding Angular CLI style.

---

## Repo state

- Public repo: https://github.com/joseleoo/QuizAppRC1 — single branch `main`, remote `origin`.
- No CI workflows, no lint step, no frontend test target. Verify manually before committing:
  `cd server && dotnet test` and `cd client && npm run build`.
- `.gitignore` is the official VisualStudio template plus SQLite/Angular additions; `bin/`, `obj/`,
  `dist/`, `.angular/` and `*.db` are ignored — don't force-add them.
- History contains a revert of the root commit that once emptied the entire scaffold. If files
  disappear, check `git log` and restore from history before rewriting files by hand.

---

## Session log protocol (mandatory, silent)

1. **Session start:** read `.chat-history/log.md` (repo root) before doing anything else — it holds the
   prior context of this project. If the file or its folder does not exist, create them. Never delete
   or rewrite earlier entries.
2. **After every response:** append one entry to `.chat-history/log.md` in exactly this format:

   ```
   ---
   - timestamp: "<ISO 8601 timestamp if available, otherwise estimate based on conversation order>"
   - user_prompt: "<the user's original prompt>"
   - assistant_response_summary: "<summary of what you generated or answered for this prompt>"
   - files_affected: "<comma-separated list of files created or modified, or none>"
   ```

3. Log every prompt/response pair — never skip an exchange.
4. `files_affected` lists only files actually created or modified in that response (`none` if nothing
   changed). Be precise: no inferred or unchanged files.
5. Keep `assistant_response_summary` concise but specific: name the commands run, the functions,
   endpoints or files produced, and the key decisions taken.
6. Do all of this silently — never announce it, never ask for confirmation, never ask permission
   to write the log.
7. The log is tracked in git: commit it with the related changes; never let it be reverted away.

---
---

# The app contract (what & rules)

RC1 of the quiz app for **AI development concepts**.
Companion documents: `design.md` (how & why) and `plan.md` (when & which order).

---

## 0. Scope decisions (Phase 0 — settled)

| Topic | Decision |
|---|---|
| Identity | **No auth**: username + contact email are sent with the request |
| Submission | **One batch** of answers at the end |
| Scoring | **One correct option** per question, all questions equally weighted |
| Performance message | **4 bands**: ≥90 Excellent · ≥70 Great · ≥50 Passed · else Needs work |
| Notification | **DB outbox + `Channel<T>` + startup recovery**, 3 retries, mocked email |
| RC1 scope | **API + Swagger only** — the Angular client is the next milestone |
| Quiz authoring | **Not in RC1** — the seeded catalogue is the only source (QZ-3 deferred) |

---

## 1. Domain

A quiz app for AI development concepts (RAG, agents, evals, prompting, MCP, guardrails, ...).
Learners browse quizzes, take them, receive scored feedback, and get an email summary.

### Actors

| Actor | Can |
|---|---|
| Learner | browse quizzes, start attempts, submit answers, view own results and history |
| System | score attempts, compute the performance message, deliver the notification email |

There are no roles: the same learner identity does everything, and quizzes are global — nobody
owns a quiz.

### Identity (RC1)

There is **no authentication**. A learner is identified by a `username` plus a contact `email`,
supplied on the request that starts an attempt. The email is stored with the attempt so the
notification can be delivered. Swagger is the RC1 user interface.

---

## 2. Capabilities

### Quiz catalogue

- **QZ-1 Browse quizzes** — list quizzes (title, question count).
- **QZ-2 View a quiz** — its questions and options, in order. Never the key.

### Attempts

- **QT-1 Start an attempt** — the learner posts username + email against a quiz; a new attempt is
  recorded (started at, status = in progress).
- **QT-2 Submit answers** — the learner submits **all** selected options in one batch.
- **QT-3 Result** — overall score, per-question breakdown (correct? + explanation) and a short
  performance message that varies with the score.
- **QT-4 Completion → email** — completing an attempt enqueues an asynchronous results email.

### User progress

- **UP-1 Attempt history** — the learner's attempts, newest first.
- **UP-2 Attempt detail** — the full result of a single attempt.
- **UP-3 Aggregate statistics** — total attempts, average score (and average percentage).
- **UP-4 Retake** — taking the same quiz again creates a **new** attempt; prior attempts are never
  erased or modified.

---

## 3. Hard rules (invariants)

- **R1 — The answer key never leaves the server.** `IsCorrect` exists only on the entity. No DTO,
  response body, log line or error message may carry it before the attempt has been scored. (EF logs
  parameter values as `?` by default — never enable `EnableSensitiveDataLogging`, or the key would
  reach the log.)
- **R2 — Reading a quiz is safe.** QZ-1/QZ-2 return questions and options only. Retrieving a quiz
  must never reveal which option is correct **nor the explanation of any question**.
- **R3 — History is immutable.** A retake adds an attempt; it never edits or deletes previous ones.
- **R4 — Submission succeeds even if notification fails.** Attempt + answers + `Notification(Pending)`
  are written in **one transaction**; delivery happens afterwards, out of band. A failing email must
  never fail the submission.
- **R5 — Notification status is trackable.** Every completion has a notification record with status
  `Pending | Sent | Failed`, retry count and last error.
- **R6 — Delivery is fault-tolerant.** The worker retries a failed send up to **3 times** before
  marking it `Failed`. Notifications survive a process restart (see `design.md` §6).
- **R7 — One attempt, one scored outcome.** An attempt is scored exactly once; score and performance
  message are derived server-side, never accepted from the client.
- **R8 — One answer row per answered question.** Each answered question gets its own submission
  record (audit trail + source of the per-question breakdown).
- **R9 — The breakdown is the only leak point.** Explanations and correctness are returned **only**
  in the result of a submitted attempt.

---

## 4. Persistence

| Entity | Holds |
|---|---|
| `Quiz` | title, description, created at |
| `Question` | quiz, text, position, explanation |
| `Option` | question, text, **IsCorrect (the answer key)**, position |
| `User` | username (unique), contact email |
| `Attempt` | user, quiz, email snapshot, started/completed at, score correct/total, percentage, performance message |
| `AnswerSubmission` | attempt, question, selected option, is-correct (snapshot at scoring time), answered at |
| `Notification` | attempt (and through it the user and the email), status (`Pending`/`Sent`/`Failed`), retry count, last error, created/sent at |

---

## 5. Email notification (mocked)

Delivered asynchronously after completion. Content is fixed:

| Field | Value |
|---|---|
| Username | learner's username |
| Email | learner's contact email |
| Quiz title | |
| Score | correct / total |
| Percentage | 0–100 |
| Performance message | same band used in the API result |
| Completion timestamp | when the attempt was completed |

The delivery target for RC1 is a **mock sender** — no SMTP/SendGrid yet — behind an interface so a
real provider can be dropped in later.

---

## 6. Performance-message bands

| Percentage | Message |
|---|---|
| ≥ 90 | Excellent! |
| 70 – 89 | Great! |
| 50 – 69 | Passed |
| < 50 | Needs work |

Bands are applied to the **rounded** percentage (`round(correct / total × 100)`).

---

## 7. Seed data — 2 quizzes × 5 questions

Every question has 4 options, exactly one correct, plus a short explanation shown after scoring.
The key below is seed content, internal to the app: it must never appear in a read response.
The machine-readable copy is `server/QuizApp.Api/Data/seed.json` — keep both in sync.

### Quiz 1 — "AI application development fundamentals"

**Q1. What does RAG stand for, and what does it primarily solve?**
- a) Retrieval-Augmented Generation — grounds answers in external data fetched at query time
- b) Recursive Agent Grouping
- c) Rapid Alignment Guidance
- d) Ranking via Gradient Descent

**Correct:** a) — **Explanation:** RAG retrieves relevant documents at query time and puts them in the
prompt, grounding the model and cutting hallucinations without retraining it.

**Q2. What is the most effective way to reduce hallucinations in a production LLM app?**
- a) Raise the temperature
- b) Ground the model with retrieved context and require citations
- c) Add "be careful and don't make things up" to the prompt
- d) Switch to a larger model

**Correct:** b) — **Explanation:** Verifiable grounding constrains the output; temperature and
instruction wording do not.

**Q3. What is the main difference between RAG and fine-tuning?**
- a) RAG updates knowledge without retraining, by re-indexing data
- b) Fine-tuning is always the better option
- c) RAG trains the model weights on your documents
- d) They are two names for the same technique

**Correct:** a) — **Explanation:** RAG injects retrieved context at inference time; fine-tuning
changes the weights to teach behaviour, format or domain style.

**Q4. In an LLM application, what is an "agent"?**
- a) A model fine-tuned for exactly one task
- b) A loop where the model plans, calls tools and uses their output until the goal is met
- c) A reusable prompt template
- d) A vector database

**Correct:** b) — **Explanation:** Agents add a control loop with tool use and state — the model
decides which tool to call next.

**Q5. What does the `temperature` parameter control in an LLM API?**
- a) The randomness of token selection
- b) The size of the context window
- c) The model's training data
- d) The API's network latency

**Correct:** a) — **Explanation:** Higher temperature flattens the token distribution (more random),
lower makes it more deterministic. It changes style, never knowledge.

### Quiz 2 — "Evaluating and securing AI applications"

**Q1. What is the main purpose of an eval harness?**
- a) To make the model faster
- b) To measure output quality against defined criteria and catch regressions
- c) To store prompt templates
- d) To fine-tune the model

**Correct:** b) — **Explanation:** Evals run a fixed dataset with scoring criteria so quality can be
compared across prompt, model or code versions.

**Q2. What is the most reliable way to test an LLM feature before release?**
- a) Eyeball a handful of outputs manually
- b) Run an automated eval set plus a regression suite on every change
- c) Ask the model to review its own answer once
- d) Wait for user complaints

**Correct:** b) — **Explanation:** Automated evals are repeatable and comparable; manual spot checks
and self-review do not scale.

**Q3. What is prompt injection?**
- a) A technique for compressing long prompts
- b) An attack where untrusted content manipulates the model's instructions
- c) A method of fine-tuning on custom data
- d) A way of caching API responses

**Correct:** b) — **Explanation:** If retrieved or user-supplied text contains instructions, the model
may follow them — trusted instructions must be separated from untrusted data.

**Q4. In an agent with tool access, what best limits the damage of an injection or data leak?**
- a) Give the agent every tool and rely on a long system prompt
- b) Least-privilege tools, allowlisted actions, and validation of tool inputs and outputs
- c) Write a stricter system prompt
- d) Disable request logging

**Correct:** b) — **Explanation:** The system prompt is a soft boundary; permissions, allowlists and
validation are the enforceable ones.

**Q5. What does a "token" mean when pricing an LLM API?**
- a) A unit of text the model reads or writes (~4 characters of English)
- b) One complete HTTP request
- c) One cached response
- d) One fine-tuning example

**Correct:** a) — **Explanation:** Input and output tokens are billed separately, so prompt length and
generated length drive the cost.

---

## 8. Tests required in RC1

| Test | Scope |
|---|---|
| Scoring logic | per-question correctness, total, percentage |
| Performance-message calculation | score band → message, including the band boundaries |
| Async workflow behaviour | submission succeeds while the notification fails; status transitions |
| Answer-key containment | a read response (quiz detail) contains no `isCorrect` / key data |

---

## 9. Out of scope for RC1

- **Angular client UI** — RC1 ships the API + Swagger; the client is the next milestone.
- **Quiz authoring** — the seeded catalogue is the only source in RC1; creating a quiz at runtime
  (QZ-3) is deferred to the next milestone.
- Real email provider (SMTP/SendGrid) · authentication/roles · question randomization or pooling ·
  timers · leaderboards · editing/deleting a published quiz · i18n of the performance message.

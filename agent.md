# QuizAppRC1 — Agent Contract (what & rules)

Scope: RC1 of the quiz app for **AI development concepts**.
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
| Quiz authoring | **Open endpoint** (anyone may create a quiz) |

---

## 1. Domain

A quiz app for AI development concepts (RAG, agents, evals, prompting, MCP, guardrails, ...).
Learners browse quizzes, take them, receive scored feedback, and get an email summary.

### Actors

| Actor | Can |
|---|---|
| Learner | browse quizzes, start attempts, submit answers, view own results and history |
| Author | create quizzes with questions, options, correct answers and explanations |
| System | score attempts, compute the performance message, deliver the notification email |

### Identity (RC1)

There is **no authentication**. A learner is identified by a `username` plus a contact `email`,
supplied on the request that starts an attempt. The email is stored with the attempt so the
notification can be delivered. Swagger is the RC1 user interface.

---

## 2. Capabilities

### Quiz catalogue

- **QZ-1 Browse quizzes** — list quizzes (title, question count, times taken).
- **QZ-2 View a quiz** — its questions and options, in order. Never the key.
- **QZ-3 Create a quiz** — title + questions, each with options, one correct option, and an
  explanation. Open endpoint.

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
  response body, log line or error message may carry it before the attempt has been scored.
- **R2 — Reading a quiz is safe.** QZ-1/QZ-2 return questions and options only. Retrieving a quiz
  must never reveal which option is correct.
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
- Real email provider (SMTP/SendGrid) · authentication/roles · question randomization or pooling ·
  timers · leaderboards · editing/deleting a published quiz · i18n of the performance message.

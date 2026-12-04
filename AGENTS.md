# AGENTS.md

Guidance for agents working in this repo. Every command below was executed and verified; the
README is not always in sync with what actually works.

## Layout

Two independent apps, no root-level build:

- `server/` — .NET 8 solution. `QuizApp.slnx` (new XML format, there is no `.sln`),
  `QuizApp.Api` (minimal API), `QuizApp.Api.Tests` (xUnit).
- `client/` — Angular 21 SPA.

## Commands

| Task | Command |
|---|---|
| Run API | `dotnet run --project server/QuizApp.Api` → http://localhost:5010 |
| Run tests | `cd server && dotnet test` |
| Single test | `cd server && dotnet test --filter FullyQualifiedName~AppDbContextTests` |
| Run client | `cd client && npm start` → http://localhost:4200 |
| Build client | `cd client && npm run build` |

Commands that do **not** work (don't guess them):

- `cd server && dotnet run` → "Couldn't find a project to run"; there is no `.csproj` in `server/`.
- `dotnet test` from the repo root → MSB1003; there is no solution at the root.
- `npm test` in `client/` → "Cannot determine project or target"; `angular.json` has no `test` target.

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
- Swagger is Swashbuckle 6.6.2 mapped only in Development; `.WithOpenApi()` comes from
  `Microsoft.AspNetCore.OpenApi` 8.0.34. This is the .NET 8 template style (`AddSwaggerGen` /
  `UseSwaggerUI`) — the .NET 9+ `AddOpenApi`/`MapOpenApi` style is *not* present.
- Dev proxy: `/api/*` → http://localhost:5010 is defined in `client/proxy.conf.json` **and** wired
  through `serve.options.proxyConfig` in `client/angular.json`. Change both if the API port moves.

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

## Repo state

- Public repo: https://github.com/joseleoo/QuizAppRC1 — single branch `main`, remote `origin`.
- No CI workflows, no lint step, no frontend test target. Verify manually before committing:
  `cd server && dotnet test` and `cd client && npm run build`.
- `.gitignore` is the official VisualStudio template plus SQLite/Angular additions; `bin/`, `obj/`,
  `dist/`, `.angular/` and `*.db` are ignored — don't force-add them.
- History contains a revert of the root commit that once emptied the entire scaffold. If files
  disappear, check `git log` and restore from history before rewriting files by hand.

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

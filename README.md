# QuizAppRC1

Hybrid quiz application: an **Angular 21** SPA and an **ASP.NET Core (.NET 8)** Web API with **EF Core + SQLite**, living together in one repository.

## Layout

```
QuizAppRC1/
├─ server/
│  ├─ QuizApp.slnx          # .NET solution (new XML format)
│  ├─ QuizApp.Api/          # Web API + EF Core + Swagger
│  └─ QuizApp.Api.Tests/    # xUnit test project
├─ client/                  # Angular standalone app
│  └─ proxy.conf.json       # dev proxy: /api → http://localhost:5010
├─ AGENTS.md                # how to work here + what & rules
├─ design.md                # how & why
├─ plan.md                  # when & which order
└─ README.md
```

## Documentation

| Document | Answers |
|---|---|
| `AGENTS.md` | how to work in this repo · **what & rules** — capabilities, hard rules, persistence, email, seed content |
| `design.md` | **how & why** — the technical decisions and the reason behind each one |
| `plan.md` | **when & which order** — the phases and how each one is verified |

## Prerequisites

- [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0) or newer
- Node.js ≥ 22.12 and npm (the Angular CLI runs through `npx`, no global install needed)

## Run the API

```powershell
dotnet run --project server/QuizApp.Api
```

- Base URL: `http://localhost:5010`
- Swagger UI: `http://localhost:5010/swagger`
- The SQLite database (`quizapp.db`) is created automatically on first start.

## Run the client

```powershell
cd client
npm install   # first time only
npm start
```

- Dev server: `http://localhost:4200`
- Any request to `/api/*` is proxied to the API (see `client/proxy.conf.json`).

## Run the tests

```powershell
cd server
dotnet test
```

## Notes

- **EF Core is pinned to 9.0.x** — the newest line that targets .NET 8 (10.x requires .NET 10).
- `Program.cs` exposes `public partial class Program` so `WebApplicationFactory`-based integration tests can be added later.
- The API currently uses `EnsureCreated()`; switch to EF migrations once real entities land (`dotnet ef migrations add Initial`).
- Angular is on **21.x** because Angular 22 requires Node ≥ 22.22.3. After upgrading Node: `npx ng update @angular/core @angular/cli`.
- To swap SQLite for SQL Server later: add the `Microsoft.EntityFrameworkCore.SqlServer` package and replace `UseSqlite(...)` with `UseSqlServer(...)` in `Program.cs`.

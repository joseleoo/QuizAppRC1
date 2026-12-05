using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using QuizApp.Api.Data;
using QuizApp.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// EF Core + SQLite — persistence for quiz data.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// Swagger/OpenAPI for API exploration during development.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Create the local database and load the seed content.
// SQLite has no migrations in this prototype, so a file left over from an older model has to go.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    try
    {
        db.Database.EnsureCreated();
        await SeedData.ApplyAsync(db);

        // SQLite keeps recent writes in the write-ahead log; fold them back so quizapp.db holds
        // the schema and the seed on its own.
        db.Database.ExecuteSqlRaw("PRAGMA wal_checkpoint(TRUNCATE);");
    }
    catch (DbException ex)
    {
        throw new InvalidOperationException(
            "The local database does not match the current model. SQLite has no migrations in this " +
            "prototype — delete server/QuizApp.Api/quizapp.db and start the API again.", ex);
    }
}

app.MapGet("/", () => Results.Json(new { app = "QuizAppRC1 API", status = "running" }))
   .WithOpenApi();

app.MapQuizEndpoints();

app.Run();

// Exposes the implicit Program class to test projects (WebApplicationFactory pattern).
public partial class Program;
